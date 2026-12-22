using System.Text.RegularExpressions;
using VisitAPI.Compiler;

namespace VisitAPI.Script;

/// `.dlg` 原文 + 各语言 `.loc` → 页面模型（SDoc）。意思全听编译器的 DlgParser（同一份源码，见 csproj）；这里只做编译器不做的两件事：
/// 把每一行的原文、注释、空行认回各自的位置（存盘照抄），把 `.loc` 的每条译文挂到它那一句上。
/// 页面模型放不进的写法（一节点几句台词之类）记进 SDoc.Locked：只能看、不能存，原文件一个字不动。
public static class ScriptRead
{
    /// 4.1 的文件头带冒号（`trader:` `start:` `trigger:` …），5.0 的不带。
    static readonly Regex OldHead = new(@"^(trader|start|trigger|first|tab|when|scene|actor)\s*:", RegexOptions.Compiled);

    /// JS 对象自带的 12 个名字（Object.prototype 上的）：网页的节点表放不下叫这些名字的节点。⚠️ 和网页 lib/dlg.js 的 JS_NAMES 是同一张表，改要两边一起改。
    static readonly HashSet<string> JsNames = new(StringComparer.Ordinal)
    {
        "__proto__", "constructor", "toString", "hasOwnProperty", "valueOf", "isPrototypeOf", "propertyIsEnumerable", "toLocaleString",
        "__defineGetter__", "__defineSetter__", "__lookupGetter__", "__lookupSetter__",
    };

    /// 读一份剧本：locs = 语言 → (键 → 译文)，locHead = 语言 → 那份 .loc 开头的说明注释（存盘照原样写回）。
    public static SDoc Read(string text, string stem, IReadOnlyDictionary<string, Dictionary<string, string>> locs,
                            IReadOnlyDictionary<string, List<string>>? locHead = null)
    {
        var lines = Lines(text, out var finalNewline);
        var sd = new SDoc { FinalNewline = finalNewline };
        if (IsOld(lines)) { sd.Old = true; return sd; }
        var parser = new DlgParser();
        var d = parser.Parse(stem, lines);
        sd.Warn.AddRange(parser.Errors);
        sd.Warn.AddRange(parser.Warnings);
        string Id(string alias) => d.Quests.TryGetValue(alias, out var q) ? q : alias;
        var bags = new Dictionary<string, Func<Dictionary<string, string>>>(StringComparer.Ordinal);
        ReadHead(sd, d, lines, Id, bags);
        ReadNodes(sd, d, lines, Id, bags);
        Attach(sd, locs, bags);
        if (locHead != null) foreach (var (lang, head) in locHead) sd.LocHead[lang] = head;
        return sd;
    }

    /// 去 BOM、换行归一成 \n（ScriptFiles.Clean）；最后那个换行单独记着（写回时照原样）。
    static List<string> Lines(string text, out bool finalNewline)
    {
        text = ScriptFiles.Clean(text);
        finalNewline = text.Length == 0 || text.EndsWith('\n');
        if (text.Length == 0) return [];
        var lines = text.Split('\n').ToList();
        if (finalNewline) lines.RemoveAt(lines.Count - 1);
        return lines;
    }

    /// 第一个节点之前出现 `trader:` 这种带冒号的头 = 4.1.6 的写法：不硬读（读错一次存盘就毁了），在内存里先转成 5.0 再读（ScriptConvert）。
    /// ⚠️ 只认文件头，别加上节点里的 `| 键:` / `bg:` 这类带冒号修饰符：台词里碰巧有「| if:」的 5.0 剧本会被认成 4.1.6（只读打开、转换还会读坏）；
    /// 没文件头的 4.1.6 认不出，导入提示教作者补一行 `trader:`（网页 cv_e_not_old）。转换（ScriptConvert.FromFile）和导入（IsOldText）都用这一个认法。
    internal static bool IsOld(IEnumerable<string> lines) =>
        lines.TakeWhile(l => !l.StartsWith('<')).Any(l => OldHead.IsMatch(l));

    /// 一份剧本的原文是不是 4.1.6 的写法（去 BOM、换行归一，同 Read）。
    public static bool IsOldText(string text) => IsOld(Lines(text, out _));

    /// 文件头：第一个节点之前的每一行，认得的进模型，其余（注释、空行、看不懂的）原样留着。
    static void ReadHead(SDoc sd, DlgDocument d, List<string> lines, Func<string, string> id,
                         Dictionary<string, Func<Dictionary<string, string>>> bags)
    {
        var first = d.Nodes.Count > 0 ? d.Nodes[0].SourceLine : lines.Count + 1;
        sd.AliasOrder = d.QuestLines.OrderBy(kv => kv.Value).Select(kv => kv.Key).ToList();
        foreach (var a in sd.AliasOrder) sd.Alias[a] = d.Quests[a];
        if (d.TraderLine > 0) { sd.Trader = d.TraderId; sd.Name = d.TraderName; bags["trader.name"] = () => sd.NameTr ??= []; }
        if (d.StartLine > 0) sd.Start = d.StartNode;
        var kinds = HeadKinds(sd, d, id);
        for (var ln = 1; ln < first; ln++)
        {
            var raw = lines[ln - 1];
            if (!kinds.TryGetValue(ln, out var h)) { sd.HeadRaw.Add(new SHead { K = "raw", V = raw }); continue; }
            if (h.K != "trigger") h.Raw = raw;   // 触发点的原文在 STrig.Raw 上
            sd.HeadRaw.Add(h);
        }
        for (var i = 0; i < d.Triggers.Count; i++)
        {
            var t = d.Triggers[i];
            sd.Triggers.Add(ScriptLines.ToTrig(t, lines[t.SourceLine - 1], id));
            // 看不懂的词、编译器不收的数模型里没有：卡上改一下这一行就悄悄没了（拼错的 onec、空格隔开的第二张图、r-3、enter -5s、(1..2, 2, 3)、
            // 同一种写了两次的第二个 `if …` / `-> …`），只能看
            if (t.Leftovers.Count > 0)
                sd.Locked.Add(Lang.L($"第 {t.SourceLine} 行：触发点里有编译器不收的写法「{string.Join(' ', t.Leftovers)}」（编译器也报错）—— 先在文本里改好",
                    $"Line {t.SourceLine}: the trigger point has something the compiler doesn't take: “{string.Join(' ', t.Leftovers)}” (the compiler reports it too) — fix it in the text first"));
            sd.TrigTr.Add(null);
            var k = i;
            // 只有写了提示语的点才收译文（存盘也只给它们写 trigger.N）；没提示语的点在 .loc 里的 trigger.N 对不上，原样留在文件末尾
            if (t.Label is { Length: > 0 }) bags[$"trigger.{t.LocIndex}"] = () => sd.TrigTr[k] ??= [];
        }
    }

    /// 文件头每种认得的行在第几行 → 它的记录（K / I），顺手把 first / when / tab / scene / actor / addon 放进模型。
    /// 写错的（`tab` 不是 `if …`、状态不认识、`when` 看不懂、空的 `first`）编译器不收，这里也不认：原样当一行留着，编译器那边报错。
    /// `addon` 写两次的（编译器报错）只认最后一行，前面那行原样留着。
    static Dictionary<int, SHead> HeadKinds(SDoc sd, DlgDocument d, Func<string, string> id)
    {
        var k = new Dictionary<int, SHead>();
        void Put(int ln, string kind, int i = 0) { if (ln > 0) k[ln] = new SHead { K = kind, I = i }; }
        Put(d.TraderLine, "trader");
        Put(d.StartLine, "start");
        sd.Addon = d.Addon;
        Put(d.AddonLine, "addon");
        for (var i = 0; i < sd.AliasOrder.Count; i++) Put(d.QuestLines[sd.AliasOrder[i]], "quest", i);
        for (var i = 0; i < d.Triggers.Count; i++) Put(d.Triggers[i].SourceLine, "trigger", i);
        if (d.First is { Length: > 0 }) { sd.First = d.First; Put(d.FirstLine, "first"); }
        if (d.Scene is { Length: > 0 }) { sd.Scene = d.Scene; Put(d.SceneLine, "scene"); }
        if (d.Actor is { Length: > 0 }) { sd.Actor = d.Actor; Put(d.ActorLine, "actor"); }
        if (d.Tab != null && QuestStatuses.TryParse(d.Tab.Statuses, out var s, out _)) { sd.Tab = id(d.Tab.Quest); sd.TabS = s; Put(d.TabLine, "tab"); }
        for (var i = 0; i < d.WhenRules.Count; i++) { sd.When.Add(ScriptLines.ToWhen(d.WhenRules[i])); Put(d.WhenRules[i].SourceLine, "when", i); }
        return k;
    }

    /// 节点：节点头到下一个节点头之间的每一行。节点头前面的空行、注释归这个节点（删节点时一起走）。
    static void ReadNodes(SDoc sd, DlgDocument d, List<string> lines, Func<string, string> id,
                          Dictionary<string, Func<Dictionary<string, string>>> bags)
    {
        var carry = new List<string>();
        for (var k = 0; k < d.Nodes.Count; k++)
        {
            var node = d.Nodes[k];
            var end = k + 1 < d.Nodes.Count ? d.Nodes[k + 1].SourceLine - 1 : lines.Count;
            var sn = new SNode { Name = node.Name, Bg = ScriptLines.BgOf(node.Bg, node.BgOnce), Bgm = node.Bgm, Raw = lines[node.SourceLine - 1], Lead = carry };
            if (node.Anims.Count > 0) sd.Locked.Add(Lang.L($"第 {node.SourceLine} 行：节点头不能写 anim（编译器也报错）—— 写在台词上",
                $"Line {node.SourceLine}: a node header can't have anim (the compiler reports it too) — put it on a trader line"));
            // 节点头写了两个 bg / bgm 的也在这里（编译器记进 HeadUnread）。⚠️ 这句话 tests\test-motion.ps1 在比，别改字
            if (node.HeadUnread) sd.Locked.Add(Lang.L($"第 {node.SourceLine} 行：节点 <{node.Name}> 的头上有看不懂、或者写错地方的东西（编译器也报错）—— 先在文本里改好",
                $"Line {node.SourceLine}: the header of node <{node.Name}> has something that can't be read or is in the wrong place (the compiler reports it too) — fix it in the text first"));
            // 节点叫 trigger：它的译文键（trigger.N）和触发点提示语的撞在一起，读进来就挂错；照编译器的报错在卡上改名，提示语的译文会挪到台词上
            if (node.Name == "trigger") sd.Locked.Add(Lang.L($"第 {node.SourceLine} 行：节点不能叫 trigger（编译器也报错：.loc 里 trigger.N 是触发点提示语的译文）—— 先在文本里改名，连同 .loc 里它那几句的键",
                $"Line {node.SourceLine}: a node can't be called trigger (the compiler reports it too: in .loc files trigger.N holds the translations of trigger point prompts) — rename it in the text first, along with the keys of its lines in the .loc files"));
            // 节点名正好是 JS 对象自带的名字（__proto__ / constructor / toString …）：编译器收，网页的节点表是普通对象、放不下它
            // （读进来看不见，存一次会挪位置或丢改动），只能看；网页起名、改名已经挡了这些名字（lib/dlg.js JS_NAMES，同一张表）
            if (JsNames.Contains(node.Name))
                sd.Locked.Add(Lang.L($"第 {node.SourceLine} 行：节点名 <{node.Name}> 和编辑器网页内部用的名字撞了，编辑器放不下它 —— 编译和游戏都不受影响；要在编辑器里改，先在文本里给它换个名字（连同跳到它的地方和 .loc 里它那几句的键）",
                    $"Line {node.SourceLine}: the node name <{node.Name}> clashes with a name the editor's web page uses internally, so the editor can't hold it — building and the game aren't affected; to edit it in the editor, rename it in the text first (along with the jumps to it and the keys of its lines in the .loc files)"));
            var reader = new NodeReader(sn, id, sd.Locked, bags);
            var at = node.Lines.Where(l => l.Kind != DlgKind.Comment).ToDictionary(l => l.SourceLine);
            carry = [];
            for (var ln = node.SourceLine + 1; ln <= end; ln++)
            {
                if (!at.TryGetValue(ln, out var l)) { carry.Add(lines[ln - 1]); continue; }   // 空行、注释
                reader.Take(l, lines[ln - 1], carry);
                carry = [];
            }
            reader.Finish();
            sd.Nodes.Add(sn);
        }
        if (sd.Nodes.Count > 0) sd.Nodes[^1].Tail = carry;
        foreach (var g in d.Nodes.GroupBy(n => n.Name).Where(g => g.Count() > 1))
            sd.Locked.Add(Lang.L($"节点 <{g.Key}> 写了 {g.Count()} 次", $"Node <{g.Key}> appears {g.Count()} times"));
    }

    /// `.loc` 的每条按键挂到那一句上；对不上任何一句的原样留着（SDoc.LocKeep），存盘写回去，不丢。
    static void Attach(SDoc sd, IReadOnlyDictionary<string, Dictionary<string, string>> locs,
                       Dictionary<string, Func<Dictionary<string, string>>> bags)
    {
        foreach (var (lang, rows) in locs)
            foreach (var (key, text) in rows)
            {
                if (text.Length == 0) continue;
                if (bags.TryGetValue(key, out var bag)) { bag()[lang] = text; continue; }
                if (!sd.LocKeep.TryGetValue(lang, out var keep)) sd.LocKeep[lang] = keep = [];
                keep.Add($"{key} = {text}");
            }
    }

    /// 一个节点里的句子 → 页面模型：旁白、（一句）台词、旁白（尾声）、选项，照这个顺序。
    sealed class NodeReader(SNode sn, Func<string, string> id, List<string> why, Dictionary<string, Func<Dictionary<string, string>>> bags)
    {
        int phase;   // 0 = 台词之前，1 = 台词之后（尾声），2 = 选项
        readonly List<DlgLine> said = [];

        public void Take(DlgLine l, string raw, List<string> lead)
        {
            var key = sn.Name + "." + l.LocIndex;
            // 同一行写了两次 bg / -> 之类（编译器也报错）：模型里只放得下一个，改一下这一行另一个就悄悄没了。节点头上的走 HeadUnread、触发点的走 Leftovers
            if (l.Twice.Count > 0)
                why.Add(ScriptLines.At(l, Lang.L($"同一行写了两次 {string.Join(" / ", l.Twice.Distinct().Select(k => $"`{k}`"))}（编译器也报错）—— 编辑器只放得下一个，先在文本里删掉多的那个",
                    $"the same line has {string.Join(" / ", l.Twice.Distinct().Select(k => $"`{k}`"))} twice (the compiler reports it too) — the editor can only hold one; delete the extra one in the text first")));
            if (l.Kind == DlgKind.Narration) Narration(l, raw, lead, key);
            else if (l.Kind == DlgKind.Npc) Npc(l, raw, lead, key);
            else Choice(l, raw, lead, key);
        }

        void Narration(DlgLine l, string raw, List<string> lead, string key)
        {
            if (phase == 2) why.Add(ScriptLines.At(l, Lang.L("选项后面又写了旁白", "narration after the options")));
            var x = ScriptLines.ToNarr(l, raw, why);
            x.Lead = lead;
            sn.Narr.Add(x);
            said.Add(l);
            bags[key] = () => x.Tr ??= [];
        }

        void Npc(DlgLine l, string raw, List<string> lead, string key)
        {
            if (phase != 0) why.Add(ScriptLines.At(l, phase == 1 ? Lang.L("一个节点写了两句台词", "two trader lines in one node") : Lang.L("选项后面又写了台词", "a trader line after the options")));
            else { sn.Npc = l.Text; sn.Audio = l.Audio; sn.NpcAt = sn.Narr.Count; sn.NpcRaw = raw; sn.NpcLead = lead; (sn.Anim, sn.Voice, sn.VoiceSec) = (l.Anims.FirstOrDefault(), l.Voice, l.VoiceSeconds); }
            if (l.Bg != null || ScriptLines.Busy(l)) why.Add(ScriptLines.At(l, Lang.L("这句台词带了编辑器还不会改的写法", "this trader line uses something the editor can't edit yet")));
            if (l.Anims.Count > 1) why.Add(ScriptLines.At(l, Lang.L($"一句写了 {l.Anims.Count} 个 `anim`（编译器也报错）—— 编辑器只放得下一个，先在文本里删掉多的那个",
                $"one line has {l.Anims.Count} `anim`s (the compiler reports it too) — the editor can only hold one; delete the extra ones in the text first")));
            phase = 1;
            said.Add(l);
            bags[key] = () => sn.NpcTr ??= [];
        }

        void Choice(DlgLine l, string raw, List<string> lead, string key)
        {
            var o = ScriptLines.ToOpt(l, raw, id, why);
            o.Lead = lead;
            sn.Opts.Add(o);
            phase = 2;
            bags[key] = () => o.Tr ??= [];
        }

        /// 末尾跳转：最后一句旁白 / 台词带的 `-> 节点`。带在别的句子上的，页面模型放不下。
        public void Finish()
        {
            var jumps = said.Where(l => l.Target != null).ToList();
            if (jumps.Count == 0) return;
            if (jumps.Count == 1 && jumps[0] == said[^1]) { sn.Jump = jumps[0].Target; return; }
            why.Add(ScriptLines.At(jumps[0], Lang.L("中间的句子带了跳转", "a line in the middle of the node has a jump")));
        }
    }
}
