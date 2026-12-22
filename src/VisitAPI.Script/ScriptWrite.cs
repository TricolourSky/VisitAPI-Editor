using System.Text.RegularExpressions;
using VisitAPI.Compiler;

namespace VisitAPI.Script;

/// 页面模型 → `.dlg` 原文。没改的行照抄原文：每个元素带着读进来时的那一行（Raw），原文那行重新读成页面模型、排成标准写法，
/// 和现在这份排出来的一样就写原文，不一样或新加的写标准写法 —— 打开就存一个字不变、只动改过的行；挪动的句子带着自己的原文走。
/// 注释、空行原样跟着它后面那个元素。
public static class ScriptWrite
{
    public static string Dlg(SDoc sd)
    {
        var c = new Ctx(sd);
        var o = new List<string>();
        Header(sd, o, c);
        foreach (var n in sd.Nodes) Node(n, o, c);
        return string.Join("\n", o) + (sd.FinalNewline && o.Count > 0 ? "\n" : "");
    }

    static void Header(SDoc sd, List<string> o, Ctx c)
    {
        var done = new HashSet<string>();
        foreach (var h in sd.HeadRaw)
        {
            var line = HeadLine(sd, h, c);
            if (line == null) continue;
            o.Add(line);
            done.Add(h.K + (h.K is "quest" or "trigger" or "when" ? ":" + h.I : ""));
        }
        // 文件头里没有这一行（新建的剧本、代码里加的触发点）：trader 放最上面，addon、start 跟在它后面，触发点放文件头末尾
        if (sd.Trader is { Length: > 0 } t && !done.Contains("trader")) o.Insert(0, ScriptLines.Trader(sd.Name ?? t, t));
        if (sd.Start is { Length: > 0 } s && !done.Contains("start"))
            o.Insert(o.FindIndex(x => x.StartsWith("trader", StringComparison.Ordinal)) + 1, ScriptLines.Start(s));
        if (sd.Addon && !done.Contains("addon"))
            o.Insert(o.FindIndex(x => x.StartsWith("trader", StringComparison.Ordinal)) + 1, ScriptLines.Addon);
        Missing(sd, o, done, c);
        for (var i = 0; i < sd.Triggers.Count; i++)
            if (!done.Contains("trigger:" + i)) o.Add(TrigLine(sd.Triggers[i], c));
    }

    /// 文件头 first / scene / actor / tab / when 页面里有、文件头里还没有那一行的：跟在最后一行文件头关键字
    /// （trader / start / scene / first / when / tab / actor）后面 —— 新的 when 排在已有的 when 后面，先后才和页面一样（写在前面的先匹配）。
    /// 网页加的时候已经补了记录（ensureHead / 新建 when），这里兜底，免得悄悄丢。
    static void Missing(SDoc sd, List<string> o, HashSet<string> done, Ctx c)
    {
        var keys = new[] { "scene", "first" }.Concat(sd.When.Select((_, i) => "when:" + i)).Concat(["tab", "actor"]);
        var add = keys.Where(k => !done.Contains(k)).Select(k => Canon(sd, k, c)).OfType<string>().ToList();
        if (add.Count > 0) o.InsertRange(o.FindLastIndex(x => HeadKey.IsMatch(x)) + 1, add);
    }

    static readonly Regex HeadKey = new(@"^(trader|start|scene|first|when|tab|actor)\s", RegexOptions.Compiled);

    /// 文件头一行的标准写法（键 first / scene / actor / tab / `when:第几条`）；值清空了（只剩空白也算）是 null —— 这一行不写（同 trader / start）。
    /// tab 有任务、一个状态都没勾的，存盘前 ScriptSave 就拦了（不在这里悄悄删掉整行）。
    static string? Canon(SDoc sd, string key, Ctx c) => key switch
    {
        "first" => !string.IsNullOrWhiteSpace(sd.First) ? ScriptLines.First(sd.First) : null,
        "scene" => !string.IsNullOrWhiteSpace(sd.Scene) ? ScriptLines.Scene(sd.Scene) : null,
        "actor" => !string.IsNullOrWhiteSpace(sd.Actor) ? ScriptLines.Actor(sd.Actor) : null,
        "tab" => !string.IsNullOrWhiteSpace(sd.Tab) && sd.TabS.Count > 0 ? ScriptLines.Tab(sd.Tab.Trim(), sd.TabS, c.Alias) : null,
        _ => int.TryParse(key.AsSpan(5), out var i) && i >= 0 && i < sd.When.Count ? ScriptLines.When(sd.When[i]) : null,
    };

    static string? HeadLine(SDoc sd, SHead h, Ctx c) => h.K switch
    {
        "trader" => sd.Trader is { Length: > 0 } t ? Ctx.PickHead(h.Raw, ScriptLines.Trader(sd.Name ?? t, t), c.TraderOf) : null,
        "start" => sd.Start is { Length: > 0 } s ? Ctx.PickHead(h.Raw, ScriptLines.Start(s), c.StartOf) : null,
        "addon" => sd.Addon ? Ctx.PickHead(h.Raw, ScriptLines.Addon, c.AddonOf) : null,
        "quest" => h.I >= 0 && h.I < sd.AliasOrder.Count && sd.Alias.TryGetValue(sd.AliasOrder[h.I], out var q)
            ? Ctx.PickHead(h.Raw, ScriptLines.Quest(sd.AliasOrder[h.I], q), c.QuestOf) : null,
        "trigger" => h.I >= 0 && h.I < sd.Triggers.Count ? TrigLine(sd.Triggers[h.I], c) : null,
        "first" or "scene" or "actor" or "tab" or "when" => ExtraHead(sd, h, c),
        _ => h.V ?? "",
    };

    /// 文件头 first / scene / actor / tab / when 一行：意思没变照抄原文，变了写标准写法（Canon），值清空了这一行就不写。
    static string? ExtraHead(SDoc sd, SHead h, Ctx c)
    {
        Func<string, string?> again = h.K switch { "first" => c.FirstOf, "scene" => c.SceneOf, "actor" => c.ActorOf, "tab" => c.TabOf, _ => c.WhenOf };
        return Canon(sd, h.K == "when" ? "when:" + h.I : h.K, c) is { } canon ? Ctx.PickHead(h.Raw, canon, again) : null;
    }

    /// 一条触发点：原文动作那一截（`-> accept X` 的 X）直接写的是 24 位任务 id 的，改了这一行也照写 id，门那一截同理；别的换成别名。
    /// ⚠️ 编译器的区域 id、启动器任务 id 拿动作那一截原文当种子，换了写法 id 就变。只看各自那一截（注释里、门上写着同一个 id 不算）；
    /// 行尾注释照样接回去（Ctx.PickHead）。
    static string TrigLine(STrig t, Ctx c)
    {
        var (act, gate) = c.TrigAliases(t.Raw);
        return Ctx.PickHead(t.Raw, ScriptLines.Trig(t, act, gate), r => c.TrigOf(r, act, gate));
    }

    /// 节点：注释 → 节点头 → 旁白 → 台词 → 尾声旁白 → 选项。末尾跳转写在最后一句旁白 / 台词后面。
    static void Node(SNode n, List<string> o, Ctx c)
    {
        // 新加的节点前面空一行，和别的节点一样
        if (n.Raw == null && n.Lead.Count == 0 && o.Count > 0 && o[^1].Trim().Length > 0) o.Add("");
        o.AddRange(n.Lead);
        o.Add(Ctx.PickHead(n.Raw, ScriptLines.Head(n.Name, n.Bg, n.Bgm), c.HeadOf));
        var at = ScriptLines.NpcSlot(n);
        var last = JumpHolder(n, at);
        for (var i = 0; i < at; i++) Narr(n.Narr[i], o, c, last == i ? n.Jump : null);
        o.AddRange(n.NpcLead);
        if (n.Npc.Trim().Length > 0) o.Add(Ctx.Pick(n.NpcRaw, ScriptLines.Npc(n.Npc, last == Npc ? n.Jump : null, n.Audio, n.Anim, n.Voice, n.VoiceSec), c.NpcOf));
        for (var i = at; i < n.Narr.Count; i++) Narr(n.Narr[i], o, c, last == i ? n.Jump : null);
        foreach (var x in n.Opts)
        {
            o.AddRange(x.Lead ?? []);
            o.Add(Ctx.Pick(x.Raw, ScriptLines.Opt(x, c.Alias), c.OptOf));
        }
        o.AddRange(n.JumpLead);
        o.AddRange(n.Tail);
    }

    const int Npc = -2, Nobody = -1;

    /// 末尾跳转挂在哪一句上：最后一句旁白（尾声有就是尾声的最后一句）/ 台词；一句都没有就挂不上（ScriptSave 先拦）。
    static int JumpHolder(SNode n, int at) =>
        n.Narr.Count > at ? n.Narr.Count - 1 : n.Npc.Trim().Length > 0 ? Npc : n.Narr.Count > 0 ? n.Narr.Count - 1 : Nobody;

    /// 这个节点的末尾跳转挂得上吗（至少有一句旁白或台词）。ScriptSave 存盘前拿它拦「写了跳转、却一句话都没有」的节点。
    internal static bool HasJumpHolder(SNode n) => JumpHolder(n, ScriptLines.NpcSlot(n)) != Nobody;

    static void Narr(SNarr x, List<string> o, Ctx c, string? jump)
    {
        o.AddRange(x.Lead ?? []);
        o.Add(Ctx.Pick(x.Raw, ScriptLines.Narr(x, jump), c.NarrOf));
    }

    /// 别名表两个方向 + 「原文那一行排成标准写法」的几种读法。
    internal sealed class Ctx
    {
        readonly Dictionary<string, string> idOf, aliasOf = new(StringComparer.OrdinalIgnoreCase);
        /// 丢弃用的：ToNarr / ToOpt 要一个列表记「为什么只能看」，这里只是把原文那一行重排成标准写法拿来比，不关心原因 ——
        /// 塞进来就不管了。一次写盘（一个 Ctx）用完就扔，不跨请求攒着。
        readonly List<string> discard = [];

        public Ctx(SDoc sd)
        {
            idOf = new(sd.Alias, StringComparer.Ordinal);
            foreach (var a in sd.AliasOrder.Concat(sd.Alias.Keys))
                if (sd.Alias.TryGetValue(a, out var q)) aliasOf.TryAdd(q, a);
        }

        public string Alias(string id) => aliasOf.TryGetValue(id, out var a) ? a : id;
        public string Id(string alias) => idOf.TryGetValue(alias, out var q) ? q : alias;

        /// 触发点原文里动作那一截、门那一截各自怎么写的：写的就是这个 id 的照写 id；写的是它的某个别名（两个别名指同一个任务时
        /// 不一定是第一个）照写那个别名（换成第一个别名的话区域 id、启动器 id 会跟着变）；否则换别名（Alias）。新加的（没有原文）两截都换别名。
        public (Func<string, string> Act, Func<string, string> Gate) TrigAliases(string? raw)
        {
            var t = raw == null ? null : ScriptLines.ParseHeader(raw).Triggers.FirstOrDefault();
            return (Keep(t?.QuestAlias), Keep(t?.If is { } g ? QuestStatuses.Split(g).Quest : null));
        }

        Func<string, string> Keep(string? spelled) => id =>
            spelled == null ? Alias(id)
            : spelled.Equals(id, StringComparison.OrdinalIgnoreCase) ? id
            : idOf.TryGetValue(spelled, out var q) && q.Equals(id, StringComparison.OrdinalIgnoreCase) ? spelled
            : Alias(id);

        /// 原文那行的意思和现在一样就写原文，否则写标准写法。
        public static string Pick(string? raw, string canon, Func<string, string?> again) =>
            raw != null && again(raw) == canon ? raw : canon;

        /// 文件头（trader / start / quest / 触发点）和节点头：编译器读之前先切掉行尾的 `# 注释`，模型里没有它 ——
        /// 意思变了要写标准写法时，把原文的行尾注释接回去，不悄悄丢掉（含转换器的「# 没认出来，原样保留: …」）。
        public static string PickHead(string? raw, string canon, Func<string, string?> again) =>
            raw == null ? canon : again(raw) == canon ? raw : canon + TailComment(raw);

        /// 行尾注释（引号外第一个 `#` 起，节点头从 `>` 后面找）连同前面两个空格；没有就是空串。
        static string TailComment(string raw)
        {
            var from = raw.TrimStart().StartsWith('<') ? Math.Max(raw.IndexOf('>') + 1, 0) : 0;
            var inQuote = false;
            for (var i = from; i < raw.Length; i++)
            {
                if (raw[i] == '"') inQuote = !inQuote;
                else if (raw[i] == '#' && !inQuote) return "  " + raw[i..].TrimEnd();
            }
            return "";
        }

        public string? HeadOf(string raw) => ScriptLines.ParseHead(raw) is { } h ? ScriptLines.Head(h.Name, ScriptLines.BgOf(h.Bg, h.BgOnce), h.Bgm) : null;
        public string? NarrOf(string raw) => ScriptLines.ParseBody(raw) is { Kind: DlgKind.Narration } l ? ScriptLines.Narr(ScriptLines.ToNarr(l, raw, discard), l.Target) : null;
        public string? NpcOf(string raw) => ScriptLines.ParseBody(raw) is { Kind: DlgKind.Npc } l
            ? ScriptLines.Npc(l.Text, l.Target, l.Audio, l.Anims.FirstOrDefault(), l.Voice, l.VoiceSeconds) : null;
        // 文件头 first / scene / actor / when / tab：原文那一行单独读一遍（编译器的解析器），排成标准写法
        public string? FirstOf(string raw) => ScriptLines.ParseHeader(raw).First is { Length: > 0 } f ? ScriptLines.First(f) : null;
        public string? SceneOf(string raw) => ScriptLines.ParseHeader(raw).Scene is { Length: > 0 } s ? ScriptLines.Scene(s) : null;
        public string? ActorOf(string raw) => ScriptLines.ParseHeader(raw).Actor is { Length: > 0 } a ? ScriptLines.Actor(a) : null;
        public string? WhenOf(string raw) => ScriptLines.ParseHeader(raw).WhenRules.FirstOrDefault() is { } w ? ScriptLines.When(ScriptLines.ToWhen(w)) : null;
        public string? TabOf(string raw) => ScriptLines.ParseHeader(raw).Tab is { } t && QuestStatuses.TryParse(t.Statuses, out var s, out _)
            ? ScriptLines.Tab(Id(t.Quest), s, Alias) : null;
        public string? OptOf(string raw) => ScriptLines.ParseBody(raw) is { Kind: DlgKind.Choice } l ? ScriptLines.Opt(ScriptLines.ToOpt(l, raw, Id, discard), Alias) : null;
        public string? TraderOf(string raw) => ScriptLines.ParseHeader(raw) is { TraderLine: > 0 } d ? ScriptLines.Trader(d.TraderName, d.TraderId) : null;
        public string? StartOf(string raw) => ScriptLines.ParseHeader(raw) is { StartLine: > 0, StartNode: { } s } ? ScriptLines.Start(s) : null;
        public string? AddonOf(string raw) => ScriptLines.ParseHeader(raw).Addon ? ScriptLines.Addon : null;
        public string? QuestOf(string raw) => ScriptLines.ParseHeader(raw).Quests.SingleOrDefault() is { Key: { } a, Value: { } q } ? ScriptLines.Quest(a, q) : null;
        public string? TrigOf(string raw, Func<string, string> act, Func<string, string> gate) =>
            ScriptLines.ParseHeader(raw).Triggers.FirstOrDefault() is { } t ? ScriptLines.Trig(ScriptLines.ToTrig(t, raw, Id), act, gate) : null;
    }
}
