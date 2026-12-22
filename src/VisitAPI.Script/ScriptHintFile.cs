using System.Text;
using System.Text.Json;
using VisitAPI.Compiler;

namespace VisitAPI.Script;

/// 提示窗页读写内容包里的 hints\*.hints，读法 / 标准写法是编译器那一份（HintFile.Read / HintFile.Format）。
/// 规矩同剧本：每一段带着原文，存盘时这条提示的标准写法和原文读出来的一样就照抄原文（手写的空格、`r5` 这种写法、任务名都不动）；
/// 备注、空行、看不懂的行原样留着；要重写的那条先读回来核对，对不上就点名拒存。写盘不在这里（接口那边走 FileBatch：先备份、失败回滚）。
public static class ScriptHintFile
{
    public const string Dir = "hints", Ext = ".hints";
    static readonly Encoding Utf8 = new UTF8Encoding(false);

    public sealed class FileModel
    {
        public string Name { get; set; } = "";
        public List<HintBlock> Blocks { get; set; } = [];
    }

    public sealed record QuestInfo(string Id, string Name, string Key, bool Dup, List<string> Conds);
    public sealed record TraderInfo(string Script, string Name, List<string> Nodes);

    /// 内容包里的 .hints，按文件名排（同编译时的顺序）。
    public static List<string> Files(string packDir)
    {
        var dir = Path.Combine(packDir, Dir);
        return !Directory.Exists(dir) ? [] : Directory.GetFiles(dir, "*" + Ext)
            .Where(f => f.EndsWith(Ext, StringComparison.OrdinalIgnoreCase)).OrderBy(f => f, StringComparer.OrdinalIgnoreCase).ToList();
    }

    public static List<FileModel> Load(string packDir) =>
        Files(packDir).Select(f => new FileModel { Name = Path.GetFileName(f), Blocks = HintFile.Read(Lines(File.ReadAllText(f, Utf8))) }).ToList();

    /// 原文切成行：去掉开头的 BOM，\r\n 和单个 \r 都算换行；最后那个换行后面不算一行。
    static List<string> Lines(string text)
    {
        var lines = ScriptFiles.Clean(text).Split('\n').ToList();
        if (lines.Count > 0 && lines[^1].Length == 0) lines.RemoveAt(lines.Count - 1);
        return lines;
    }

    /// 一份文件要写成的行。一条提示都不剩、也没有别的字（只有空行）= 空表，调用方删文件。
    /// 有一条提示写出去读不回原样（标题里带英文双引号、节点名带空格…）就回 null，bad 是它的标题和原因。
    public static List<string>? Render(List<HintBlock> blocks, out string? bad)
    {
        bad = null;
        var lines = new List<string>();
        foreach (var b in blocks)
        {
            if (b.Type != "hint" || b.Hint == null) { lines.AddRange(b.Raw); continue; }
            var want = HintFile.Format(b.Hint);
            if (Same(b.Raw, want)) { lines.AddRange(b.Raw); continue; }
            if (Unwritable(b.Hint) is { } plain) { bad = $"{b.Hint.Title}: {plain}"; return null; }
            if (!Same(want, want, out var why)) { bad = $"{b.Hint.Title}: {why}"; return null; }
            lines.AddRange(want);
            // 原文里夹在这条提示和它的译文之间的备注 / 空行：重写时挪到这条后面，不丢
            lines.AddRange(b.Raw.Where(l => l.Trim().Length == 0 || l.TrimStart().StartsWith('#')));
        }
        return lines.All(l => l.Trim().Length == 0) ? [] : lines;
    }

    /// 最常见的两种写不出去，先用人话说（剩下的靠写出来再读回去核对兜底）：字里带英文双引号（一行里靠它分标题 / 正文）、译文标题里带竖线（靠它分标题 / 正文）。
    static string? Unwritable(HintEntry h)
    {
        var words = new[] { h.Title, h.Text }.Concat(h.Tr.Values.SelectMany(t => new[] { t.Title, t.Text }));
        if (words.Any(w => (w ?? "").Contains('"'))) return Lang.L("标题 / 正文里不能用英文双引号 \"，换成「」或 “”", "titles / texts can't contain the straight double quote \"; use 「」 or “” instead");
        if (h.Tr.Values.Any(t => (t.Title ?? "").Contains('|'))) return Lang.L("别的语言的标题里不能有竖线 |", "titles in other languages can't contain a vertical bar |");
        return null;
    }

    static bool Same(List<string> raw, List<string> want) => Same(raw, want, out _);

    /// 这几行读出来正好是一条提示，而且它的标准写法就是 want。
    static bool Same(List<string> raw, List<string> want, out string why)
    {
        why = "";
        if (raw.Count == 0) return false;
        var back = HintFile.Read(raw);
        if (back.Count != 1 || back[0].Hint == null) { why = back.FirstOrDefault(x => x.Error != null)?.Error ?? Lang.L("写出来不是一条提示", "written out, it doesn't read back as one hint"); return false; }
        if (HintFile.Format(back[0].Hint!).SequenceEqual(want)) return true;
        why = Lang.L("写出来再读回来不一样", "written out and read back, it comes out different");
        return false;
    }

    /// 任务库里的任务：名字、当词写的样子（HintInputs.NameKey）、重名没有、目标（所有条件组的顶层条件）。读法同编译（ScriptHints）。
    public static List<QuestInfo> Quests(string packDir)
    {
        var all = new List<(string Id, string Name, List<string> Conds)>();
        foreach (var f in ScriptHints.QuestFiles(packDir))
            try
            {
                using var doc = JsonDocument.Parse(ScriptFiles.Json(f), ScriptFiles.LenientJson);
                if (doc.RootElement.ValueKind != JsonValueKind.Object) continue;
                foreach (var q in doc.RootElement.EnumerateObject().Where(q => q.Value.ValueKind == JsonValueKind.Object))
                    all.Add((q.Name, QuestKinds.Str(q.Value, "QuestName") ?? "", ScriptHints.Conditions(q.Value).ToList()));
            }
            catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException) { }
        var count = all.Where(q => q.Name.Trim().Length > 0).GroupBy(q => HintInputs.NameKey(q.Name), StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.Count());
        return all.Select(q => new QuestInfo(q.Id, q.Name, q.Name.Trim().Length > 0 ? HintInputs.NameKey(q.Name) : "",
            q.Name.Trim().Length > 0 && count[HintInputs.NameKey(q.Name)] > 1, q.Conds)).ToList();
    }

    /// 工作区里每份剧本的商人名和节点（`talk 商人 节点` 挑用）。读不动的那份跳过。
    public static List<TraderInfo> Traders(string scriptDir)
    {
        var all = new List<TraderInfo>();
        foreach (var f in ScriptBuild.Scripts(scriptDir))
            try
            {
                var script = Path.GetFileNameWithoutExtension(f);
                var doc = new DlgParser().Parse(script, File.ReadAllLines(f, Utf8));
                all.Add(new TraderInfo(script, doc.TraderName, doc.Nodes.Select(n => n.Name).ToList()));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        return all;
    }
}
