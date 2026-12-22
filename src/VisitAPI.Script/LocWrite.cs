namespace VisitAPI.Script;

/// 页面模型 → 每种语言一份 `.loc`（整份重写，格式同转换器 `NewDlgWriter.WriteLoc`）。
/// 键按句子现在的位置重排（`节点.第几句`，和编译器 LocIndex 同一个数法），所以插句 / 删句 / 挪句译文都跟着句子走。
/// `# 原文` 跟着中文更新；开头的说明注释照原样；对不上任何一句的放在末尾原样留着。
public static class LocWrite
{
    const string KeepHead = "# ── 对不上任何一句的译文（原文删了，或者键是手写的）：原样留着，用不上可以删；键前面的 ~ 是编辑器加的（原来的键被新句子占了） ──";
    /// 「对不上的译文」那一段的小标题（新旧说法都认这个开头）：读的时候认出来原样记下（SDoc.LocKeepHead），存盘照写。
    public const string KeepHeadStart = "# ── 对不上任何一句的译文";

    /// 要写的语言 = 页面里出现过的 + 原来就有 .loc 的（一条译文都没了的语言也照样写一份，不悄悄删文件）。
    public static Dictionary<string, string> Locs(SDoc sd, IEnumerable<string> existing)
    {
        var langs = new SortedSet<string>(existing, StringComparer.OrdinalIgnoreCase);
        var rows = Rows(sd).ToList();
        foreach (var r in rows) foreach (var l in r.Tr.Keys) langs.Add(l);
        foreach (var l in sd.LocKeep.Keys) langs.Add(l);
        return langs.ToDictionary(l => l, l => One(sd, rows, l), StringComparer.OrdinalIgnoreCase);
    }

    /// 一句能翻的：键、中文原文、译文表；Node = 它在哪个节点（节点之间空一行加一个小标题）。
    public sealed record Row(string Key, string Text, Dictionary<string, string> Tr, string? Node);

    /// 按写进 .dlg 的顺序列出每一句能翻的（商人名 → 触发点 → 各节点）。
    public static IEnumerable<Row> Rows(SDoc sd)
    {
        if (sd.Trader is { Length: > 0 }) yield return new Row("trader.name", sd.Name ?? sd.Trader, sd.NameTr ?? [], null);
        var n = 0;
        foreach (var i in TriggerOrder(sd))
        {
            n++;
            var t = sd.Triggers[i];
            if (t.Prompt.Length > 0) yield return new Row($"trigger.{n}", t.Prompt, (i < sd.TrigTr.Count ? sd.TrigTr[i] : null) ?? [], null);
        }
        foreach (var node in sd.Nodes)
        {
            var k = 0;
            foreach (var (text, tr) in Speakable(node)) yield return new Row($"{node.Name}.{++k}", text, tr ?? [], node.Name);
        }
    }

    /// 触发点在写出来的文件里的顺序（编译器按出现顺序数 trigger.N）：文件头里排着的先，没排进去的跟在后面。
    public static IEnumerable<int> TriggerOrder(SDoc sd)
    {
        var seen = new HashSet<int>();
        foreach (var h in sd.HeadRaw)
            if (h.K == "trigger" && h.I >= 0 && h.I < sd.Triggers.Count && seen.Add(h.I)) yield return h.I;
        for (var i = 0; i < sd.Triggers.Count; i++) if (seen.Add(i)) yield return i;
    }

    /// 节点里能翻的句子，按写进文件的顺序：旁白、台词、尾声旁白、选项。
    static IEnumerable<(string Text, Dictionary<string, string>? Tr)> Speakable(SNode n)
    {
        var at = ScriptLines.NpcSlot(n);
        for (var i = 0; i < at; i++) yield return (n.Narr[i].Text.Trim(), n.Narr[i].Tr);
        if (n.Npc.Trim().Length > 0) yield return (n.Npc.Trim(), n.NpcTr);
        for (var i = at; i < n.Narr.Count; i++) yield return (n.Narr[i].Text.Trim(), n.Narr[i].Tr);
        foreach (var o in n.Opts) yield return (o.T.Trim(), o.Tr);
    }

    static string One(SDoc sd, List<Row> rows, string lang)
    {
        var o = new List<string>(sd.LocHead.TryGetValue(lang, out var head) && head.Count > 0 ? head : DefaultHead(lang));
        string? node = null;
        foreach (var r in rows)
        {
            if (!r.Tr.TryGetValue(lang, out var text) || text.Trim().Length == 0) continue;
            if (r.Node != null && r.Node != node) { o.Add(""); o.Add($"# ── {r.Node} ──"); node = r.Node; }
            o.Add("# " + r.Text);
            o.Add($"{r.Key} = {text.Trim()}");
        }
        if (sd.LocKeep.TryGetValue(lang, out var keep) && keep.Count > 0)
        {
            o.Add("");
            o.Add(sd.LocKeepHead.TryGetValue(lang, out var kh) && kh.TrimStart().StartsWith(KeepHeadStart, StringComparison.Ordinal)
                && kh.IndexOfAny(['\r', '\n']) < 0 ? kh : KeepHead);
            o.AddRange(keep);
        }
        return string.Join("\n", o) + "\n";
    }

    static List<string> DefaultHead(string lang) =>
        [$"# {lang} 译文 —— VisitAPI 编辑器生成。左边的键不要改，改了就对不上原文。", "# 一行一句；`#` 开头是原文参考，不是译文。", ""];

    /// 一份 .loc 开头的说明注释：第一个空行之前全是 `#` 才算（连那个空行一起），否则没有。
    public static List<string>? HeadOf(IReadOnlyList<string> lines)
    {
        var blank = -1;
        for (var i = 0; i < lines.Count; i++) { if (lines[i].Trim().Length == 0) { blank = i; break; } }
        if (blank <= 0 || lines.Take(blank).Any(l => !l.TrimStart().StartsWith('#'))) return null;
        return lines.Take(blank + 1).ToList();
    }
}
