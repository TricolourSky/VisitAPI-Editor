using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using VisitAPI.Compiler;

namespace VisitAPI.Script;

/// 一行的两头：编译器读出来的东西 → 页面模型（To…），页面模型 → 标准写法的一行（Head / Narr / Npc / Opt / Trig …）。
/// 标准写法同转换器（`tools\DlgConvert\NewDlgWriter.cs`）：修饰符前面两个空格、带空格的加引号。
/// 存盘时「意思没变就照抄原文」靠的是：原文那行读成页面模型、再排成标准写法，和现在这份排出来的一比。
public static class ScriptLines
{
    static readonly string[] ActKinds = ["accept", "complete", "handover"];
    static readonly Regex Space = new(@"\s", RegexOptions.Compiled);
    static readonly Regex Label = new("\"[^\"]*\"", RegexOptions.Compiled);
    static readonly Regex Pos = new(@"\(\s*(-?[\d.]+)\s*,\s*(-?[\d.]+)\s*,\s*(-?[\d.]+)\s*\)", RegexOptions.Compiled);

    // ───────────────────────── 页面模型 → 标准写法 ─────────────────────────

    /// 带空格的加引号，不然会被当成两个词（同转换器）；带 # 的也加：节点头、文件头编译器先切掉 # 后面的注释，
    /// 引号里的不切（`bgm track#1.ogg` 不加引号读回来只剩 `track`、整份拒存）。
    static string Token(string s) => Space.IsMatch(s) || s.Contains('#') ? $"\"{s}\"" : s;

    /// 页面里背景写成「文件名」或「文件名 once」（视频只播一次）。
    static (string File, bool Once) SplitBg(string bg) =>
        bg.EndsWith(" once", StringComparison.Ordinal) ? (bg[..^5].TrimEnd(), true) : (bg, false);

    public static string? BgOf(string? file, bool once) => file == null ? null : once ? file + " once" : file;

    /// 台词排在第几条旁白之后（后面的是尾声旁白）：没写（NpcAt = null）就排在全部旁白后面，越界的夹回 0～旁白条数。
    /// 写手、存盘前的检查、读回核对、.loc 的键都按这一个数排。⚠️ 不做成 SNode 的属性：那样会多进网页收发的 JSON。
    internal static int NpcSlot(SNode n) => Math.Clamp(n.NpcAt ?? n.Narr.Count, 0, n.Narr.Count);

    static string Bg(string? bg)
    {
        if (string.IsNullOrWhiteSpace(bg)) return "";
        var (file, once) = SplitBg(bg.Trim());
        return "  bg " + Token(file) + (once ? " once" : "");
    }

    static string To(string? target) => string.IsNullOrWhiteSpace(target) ? "" : "  -> " + target.Trim();
    static string Bgm(string? bgm) => string.IsNullOrWhiteSpace(bgm) ? "" : "  bgm " + Token(bgm.Trim());
    static string Audio(string? audio) => string.IsNullOrWhiteSpace(audio) ? "" : "  audio " + Token(audio.Trim());

    public static string Head(string name, string? bg, string? bgm = null) => "<" + name + ">" + Bg(bg) + Bgm(bgm);
    public static string Narr(SNarr x, string? jump) => "> " + x.Text.Trim() + To(jump) + Bg(x.Bg) + Audio(x.Audio);
    /// 台词：`台词  -> 去向  audio …  anim 动作  voice 语音 [秒数]`（编译器从行尾往前吃，秒数紧跟语音名）。
    public static string Npc(string text, string? jump, string? audio = null, string? anim = null, string? voice = null, string? sec = null) =>
        text.Trim() + To(jump) + Audio(audio) + (string.IsNullOrWhiteSpace(anim) ? "" : "  anim " + anim.Trim())
        + (string.IsNullOrWhiteSpace(voice) ? "" : "  voice " + Token(voice.Trim()) + (string.IsNullOrWhiteSpace(sec) ? "" : " " + sec.Trim()));
    public static string Trader(string name, string id) => $"trader  {Token(name)}  {id}";
    public static string Start(string node) => $"start   {node}";
    /// 文件头 `addon`（给原版商人入口页加选项的加话剧本，不带参数）。
    public const string Addon = "addon";
    public static string Quest(string alias, string id) => $"quest   {alias}  {id}";

    // 文件头 first / scene / actor / tab / when（写法同转换器 / DlgParser.Headers.cs）
    public static string First(string node) => $"first   {node.Trim()}";
    public static string Scene(string scene) => $"scene   {Token(scene.Trim())}";
    public static string Actor(string actor) => $"actor   {actor.Trim()}";
    public static string Tab(string quest, IEnumerable<int> statuses, Func<string, string> alias) =>
        $"tab     if {alias(quest)}={string.Join("/", statuses.Select(StatusName))}";
    public static string When(SWhen w) => "when    " + string.Join("  ", w.Conds.Select(Cond)) + "  -> " + w.Node.Trim();
    /// 数写成定点（`0.00001`，不写成 `1E-05`：编译器只认 `[-+]?[\d.]+`，读不懂整份拒存）
    static string Cond(SCond c) => c.F + (c.Le ? "<=" : ">=") + Fixed(c.V);

    /// 数的定点写法，一位不丢：照最短能读回原数的写法（`R`）展开指数。
    /// ⚠️ 别换成「0.###…」这种格式串：`1e-20` 会写成 0、大数丢位，读回核对两边是同一个错数、查不出来。
    static string Fixed(double v)
    {
        var r = v.ToString("R", CultureInfo.InvariantCulture);
        var e = r.IndexOfAny(['E', 'e']);
        if (e < 0 || !double.IsFinite(v)) return r;
        var exp = int.Parse(r[(e + 1)..], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
        var mant = r[..e];
        var sign = mant.StartsWith('-') ? "-" : "";
        mant = mant.TrimStart('-');
        var dot = mant.IndexOf('.');
        var digits = mant.Replace(".", "");
        var point = (dot < 0 ? mant.Length : dot) + exp;   // 小数点落在 digits 的第几位后面
        var s = point <= 0 ? "0." + new string('0', -point) + digits
              : point >= digits.Length ? digits + new string('0', point - digits.Length)
              : digits[..point] + "." + digits[point..];
        return sign + s;
    }

    /// 选项：`- 文字  -> 去向  confirm 键 -> 否  accept …  complete …  handover …  if …  ifnot …  done …  setstatus …  set …  ifvar …
    /// standing …  ifitems …  once  always`。⚠️ confirm 必须紧跟在去向后面：编译器从行尾往前吃，`confirm 键` 吃到时把刚吃的 `-> 否` 当成它的「否」。
    public static string Opt(SOpt o, Func<string, string> alias)
    {
        var sb = new StringBuilder("- " + o.T.Trim()).Append(To(o.To));
        if (!string.IsNullOrWhiteSpace(o.Confirm?.Key))
            sb.Append("  confirm ").Append(o.Confirm.Key.Trim()).Append(string.IsNullOrWhiteSpace(o.Confirm.No) ? "" : " -> " + o.Confirm.No.Trim());
        foreach (var a in Acts(o)) sb.Append("  ").Append(a.Kind).Append(' ').Append(alias(a.Q.Trim()));
        foreach (var g in Gates(o)) sb.Append("  ").Append(g.Kind).Append(' ').Append(Gate(g, alias));
        if (!string.IsNullOrWhiteSpace(o.Done)) sb.Append("  done ").Append(o.Done.Trim());
        if (o.Setst is { Q.Length: > 0 } ss) sb.Append("  setstatus ").Append(alias(ss.Q.Trim())).Append('=').Append(StatusName(ss.V));
        if (o.Setvar is { N.Length: > 0 } s) sb.Append($"  set {s.N}={s.V}");
        if (o.Ifvar is { N.Length: > 0 } v) sb.Append($"  ifvar {v.N}={v.V}");
        if (o.Standing is { } st && st.D != 0) sb.Append("  standing ").Append(Signed(st.D));
        if (o.Ifitems is { } it) sb.Append("  ifitems").Append(it.Q.Length > 0 ? " " + alias(it.Q) : "");
        if (o.Once) sb.Append("  once");
        if (o.Always) sb.Append("  always");
        return sb.ToString();
    }

    /// 这条选项对任务做的事，按 accept → complete → handover 排（空的不算）。
    public static IEnumerable<SAct> Acts(SOpt o) =>
        new[] { o.Act }.Concat(o.ExtraActs ?? []).OfType<SAct>().Where(a => a.Q.Trim().Length > 0)
            .OrderBy(a => Array.IndexOf(ActKinds, a.Kind));

    /// 这条选项的门：`if` 在前、`ifnot` 在后（读回来分不出两种之间原来的先后，排定了两边才比得上）；没选任务的不算。
    public static IEnumerable<SGate> Gates(SOpt o) =>
        new[] { o.Gate, o.Gate2 }.OfType<SGate>().Where(g => g.Q.Trim().Length > 0).OrderBy(g => g.Kind == "ifnot" ? 1 : 0);

    static string Gate(SGate g, Func<string, string> alias) =>
        alias(g.Q.Trim()) + (g.S.Count == 0 ? "" : "=" + string.Join("/", g.S.Select(StatusName)));

    /// 状态号 → 名字（编译器认的 11 个，0～10）；别的数照写数。
    static string StatusName(int i) =>
        i >= 0 && i < QuestStatuses.Names.Length ? QuestStatuses.Names[i] : i.ToString(CultureInfo.InvariantCulture);

    /// 好感同 when 的数：定点、一位不丢
    static string Signed(double d) => (d > 0 ? "+" : "") + Fixed(d);

    /// 触发点：头（类型 图 坐标 enter 半径 once）单空格，后面（去向 auto if done "提示语" zone）两个空格。
    /// 半径 / 秒数写成读回来的那个样子（`3.0` → `3`、`.5` → `0.5`），不然读回核对对不上、整份拒存。
    /// ⚠️ 节点名正好叫 start / accept / finish / fail 时 `-> 节点` 放到最后：编译器见到 `-> start 下一个词` 会当成开始章节。
    /// 任务 id 怎么写：动作那一截用 alias，门那一截用 gate（不给就同 alias；两截分开定，见 ScriptWrite.TrigLine）
    public static string Trig(STrig t, Func<string, string> alias, Func<string, string>? gate = null)
    {
        var head = new List<string> { t.Kind, t.Place };
        if (t.X != null && t.Y != null && t.Z != null) head.Add($"({t.X}, {t.Y}, {t.Z})");
        if (t.Enter.Length > 0) head.Add($"enter {Number(t.Enter)}s");
        if (t.Dist.Length > 0) head.Add("r" + Number(t.Dist));
        if (t.Once) head.Add("once");
        var tail = new List<string>();
        var nodeLast = t.Node is "start" or "accept" or "finish" or "fail";
        if (t.Node.Length > 0 && !nodeLast) tail.Add("-> " + t.Node);
        foreach (var (k, q) in new[] { ("accept", t.Accept), ("finish", t.Finish), ("start", t.Start), ("fail", t.Fail) })
            if (q.Length > 0) tail.Add($"-> {k} {alias(q)}");
        if (t.Auto) tail.Add("auto");
        if (t.Gate.Length > 0) tail.Add("if " + GateLeft(t.Gate, gate ?? alias));
        if (t.Done.Length > 0) tail.Add("done " + t.Done);
        if (t.Prompt.Length > 0) tail.Add($"\"{t.Prompt}\"");
        if (t.Zone.Length > 0) tail.Add("zone " + t.Zone);
        if (nodeLast) tail.Add("-> " + t.Node);
        var h = string.Join(' ', head);
        return tail.Count == 0 ? h : h + "  " + string.Join("  ", tail);
    }

    /// 数字照读回来的写法（最短、不丢精度，同 ToTrig）；看不懂的原样（读回核对会点名）。
    static string Number(string s) =>
        double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) && double.IsFinite(d) ? d.ToString(CultureInfo.InvariantCulture) : s;

    /// `任务=状态/状态` 只换左边那一截（别名 ⇄ id），右边原样。
    static string GateLeft(string expr, Func<string, string> map)
    {
        var eq = expr.IndexOf('=');
        return eq < 0 ? map(expr) : map(expr[..eq]) + expr[eq..];
    }

    // ───────────────────────── 编译器读出来的 → 页面模型 ─────────────────────────

    /// 旁白 / 台词身上除了背景、跳转、语音之外还写了别的（任务、记号、条件、once、bgm…）：页面模型放不下。
    /// 台词上一个 anim、一个 voice 放得下，旁白上的放不下（编译器也报错，见 ToNarr）。
    public static bool Busy(DlgLine l) =>
        l.Sets.Count + l.Ifs.Count + l.IfNots.Count + l.IfVars.Count + l.IfDones.Count + l.Accepts.Count + l.Completes.Count + l.SetStatuses.Count > 0
        || l.Standing != null || l.HandoverQuest != null || l.IfItems || l.ConfirmKey != null || l.Once || l.Always || l.Bgm != null;

    public static SNarr ToNarr(DlgLine l, string raw, List<string> why)
    {
        if (Busy(l) || l.Anims.Count > 0 || l.Voice != null) why.Add(At(l, Lang.L("这句旁白带了编辑器还不会改的写法", "this narration uses something the editor can't edit yet")));
        return new SNarr { Text = l.Text, Bg = BgOf(l.Bg, l.BgOnce), Audio = l.Audio, Raw = raw };
    }

    public static SOpt ToOpt(DlgLine l, string raw, Func<string, string> id, List<string> why)
    {
        var o = new SOpt { T = l.Text, To = l.Target, Raw = raw, Once = l.Once, Always = l.Always };
        if (l.Bg != null) why.Add(At(l, Lang.L("选项带了背景", "the option has a background")));
        if (l.Audio != null || l.Anims.Count > 0 || l.Voice != null || l.Bgm != null) why.Add(At(l, Lang.L("选项带了 audio / anim / bgm / voice（选项上编译器也不认）",
            "the option has audio / anim / bgm / voice (the compiler doesn't take them on options either)")));
        OptActs(o, l, id, why);
        OptGates(o, l, id, why);
        if (l.IfVars.Count > 1) why.Add(At(l, Lang.L("一条选项写了几个 ifvar", "one option has several ifvar")));
        // `ifvar 名字` 不写值 = 等于 1（同编译器 NativeEmitter.VarCond）
        else if (l.IfVars.Count == 1) o.Ifvar = l.IfVars[0].Contains('=') ? ToVar(l.IfVars[0], l, why) : new SVar { N = l.IfVars[0], V = 1 };
        // `done 目标id`：页面上一条（编译器认几条，写了几条的放不下）
        if (l.IfDones.Count > 1) why.Add(At(l, Lang.L("一条选项写了几个 done", "one option has several done")));
        else if (l.IfDones.Count == 1) o.Done = l.IfDones[0];
        if (l.Sets.Count > 1) why.Add(At(l, Lang.L("一条选项写了几个 set", "one option has several set")));
        else if (l.Sets.Count == 1) o.Setvar = ToVar(l.Sets[0].Name + "=" + l.Sets[0].Value, l, why);
        if (l.Standing != null) o.Standing = ToStanding(l.Standing, l, why);
        if (l.IfItems) o.Ifitems = new SItems { Q = l.IfItemsQuest == null ? "" : id(l.IfItemsQuest) };
        if (l.ConfirmKey != null) o.Confirm = new SConfirm { Key = l.ConfirmKey, No = l.ConfirmNo };
        return o;
    }

    /// 接 / 交 / 上交、改状态：每种一个（多写的编译器也报错，页面模型放不下）。
    static void OptActs(SOpt o, DlgLine l, Func<string, string> id, List<string> why)
    {
        if (l.Accepts.Count > 1 || l.Completes.Count > 1) why.Add(At(l, Lang.L("一条选项接 / 交了几个任务", "one option accepts / completes several quests")));
        if (l.SetStatuses.Count > 1) why.Add(At(l, Lang.L("一条选项写了几个 setstatus", "one option has several setstatus")));
        var acts = new List<SAct>();
        if (l.Accepts.Count > 0) acts.Add(new SAct { Kind = "accept", Q = id(l.Accepts[0]) });
        if (l.Completes.Count > 0) acts.Add(new SAct { Kind = "complete", Q = id(l.Completes[0]) });
        if (l.HandoverQuest != null) acts.Add(new SAct { Kind = "handover", Q = id(l.HandoverQuest) });
        o.Act = acts.FirstOrDefault();
        o.ExtraActs = acts.Count > 1 ? acts.Skip(1).ToList() : null;
        if (l.SetStatuses.Count > 0) o.Setst = ToSetSt(l.SetStatuses[0], id, l, why);
    }

    /// 门：`if` 的在前、`ifnot` 的在后，最多两道（页面上就两道）。
    static void OptGates(SOpt o, DlgLine l, Func<string, string> id, List<string> why)
    {
        var gates = l.Ifs.Select(e => ToGate(e, "if", id, l, why)).Concat(l.IfNots.Select(e => ToGate(e, "ifnot", id, l, why))).ToList();
        if (gates.Count > 2) why.Add(At(l, Lang.L("一条选项写了三道以上的门（if / ifnot）", "one option has three or more gates (if / ifnot)")));
        o.Gate = gates.ElementAtOrDefault(0);
        o.Gate2 = gates.ElementAtOrDefault(1);
    }

    /// `任务=状态/状态`；只写任务不写状态 = 进行中（同编译器）。状态认名字和 0～10 的数（QuestStatuses），认不出的放不进页面模型。
    static SGate ToGate(string expr, string kind, Func<string, string> id, DlgLine l, List<string> why)
    {
        var (q, list) = QuestStatuses.Split(expr);
        var g = new SGate { Kind = kind, Q = id(q) };
        if (list == null) g.S.Add(QuestStatuses.Started);
        else if (QuestStatuses.TryParse(list, out var s, out var bad)) g.S.AddRange(s);
        else why.Add(At(l, Lang.L($"不认识的任务状态「{bad}」", $"unknown quest status “{bad}”")));
        return g;
    }

    static SSetSt ToSetSt((string Quest, string Status) s, Func<string, string> id, DlgLine l, List<string> why)
    {
        var v = QuestStatuses.Index(s.Status);
        if (v < 0) why.Add(At(l, Lang.L($"setstatus 的状态「{s.Status}」不认识", $"unknown setstatus status “{s.Status}”")));
        return new SSetSt { Q = id(s.Quest), V = v };
    }

    public static SWhen ToWhen(DlgWhen w) =>
        new() { Node = w.Node, Conds = w.Conds.Select(c => new SCond { F = c.Field, Le = c.Op == "<=", V = c.Value }).ToList() };

    static SVar? ToVar(string expr, DlgLine l, List<string> why)
    {
        var eq = expr.IndexOf('=');
        if (eq > 0 && int.TryParse(expr[(eq + 1)..], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var v))
            return new SVar { N = expr[..eq], V = v };
        why.Add(At(l, Lang.L($"记号「{expr}」要写成 名字=整数", $"the flag “{expr}” has to be written name=integer")));
        return null;
    }

    static SStanding? ToStanding(string s, DlgLine l, List<string> why)
    {
        if (double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var d)) return new SStanding { D = d };
        why.Add(At(l, Lang.L($"好感「{s}」不是数字", $"standing “{s}” isn't a number")));
        return null;
    }

    public static STrig ToTrig(DlgTrigger t, string raw, Func<string, string> id)
    {
        var s = new STrig
        {
            Kind = t.Scope, Place = string.Join(',', t.Places), Node = t.TargetNode ?? "", Once = t.Once, Auto = t.Auto,
            // 半径照原文的精度（别用 "0.####"：改一下这一行就剩 4 位小数）
            Dist = t.Radius is { } r ? r.ToString(CultureInfo.InvariantCulture) : "",
            Enter = t.EnterSeconds is { } e ? e.ToString(CultureInfo.InvariantCulture) : "",
            Gate = t.If == null ? "" : GateLeft(t.If, id), Done = t.IfDone ?? "", Prompt = t.Label ?? "", Zone = t.ZoneName ?? "", Raw = raw,
        };
        var q = t.QuestAlias == null ? "" : id(t.QuestAlias);
        if (t.QuestAction == "accept") s.Accept = q;
        else if (t.QuestAction == "finish") s.Finish = q;
        else if (t.QuestAction == "start") s.Start = q;
        else if (t.QuestAction == "fail") s.Fail = q;
        // 坐标照原文的字符串留着（0.09 不会变成 0.0900000036）；编译器也是先摘掉提示语再找坐标
        var pos = Pos.Match(Label.Replace(raw, "", 1));
        if (t.Position != null && pos.Success) (s.X, s.Y, s.Z) = (pos.Groups[1].Value, pos.Groups[2].Value, pos.Groups[3].Value);
        return s;
    }

    /// 原因前面补上这一句的行号（「第 N 行：」/「Line N: 」，跟着 Compiler.Lang 的语言）。
    public static string At(DlgLine l, string what) => Lang.At(l.SourceLine) + what;

    // ───────────────────────── 单独读一行 ─────────────────────────

    /// 垫一个假文件头，让编译器的解析器只读这一行（台词行的意思不看上下文）。
    const string Stub = "trader x 000000000000000000000000";

    public static DlgLine? ParseBody(string raw) =>
        new DlgParser().Parse("_", [Stub, "<_>", raw]).Nodes.FirstOrDefault()?.Lines.FirstOrDefault(l => l.Kind != DlgKind.Comment);

    public static DlgNode? ParseHead(string raw) => new DlgParser().Parse("_", [Stub, raw]).Nodes.FirstOrDefault();

    public static DlgDocument ParseHeader(string raw) => new DlgParser().Parse("_", [raw]);
}
