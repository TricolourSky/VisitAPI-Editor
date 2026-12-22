using System.Text;
using System.Text.Json;
using VisitAPI.Compiler;

namespace VisitAPI.Script;

/// 剧情提示小窗：内容包里手写的 hints\*.hints，保存即编译时一起编成 hints\<文件名>.json。读法 / 编法是编译器那一份（HintFile）；
/// 这里只管把它要的东西从盘上读好：任务库里的任务名和目标（任务写名字、done 找任务）、工作区里每份剧本的商人名（talk 商人 节点）。
/// 先编提示、再编对话：「对话结束弹」的记号要交给对话的编译（Built.Marks）。
public static class ScriptHints
{
    const string Dir = "hints", Ext = ".hints";
    static readonly Encoding Utf8 = new UTF8Encoding(false);

    public sealed class Built
    {
        /// 读不动（被别的程序占着、没权限）：「文件名: 原因」。这时没编，照写盘出错说。
        public string? Failed;
        /// 写错的：文件名 → 「第 N 行：原因」（英文界面是「Line N: 」）。有一条就整批不写。
        public List<(string File, List<string> Errors)> Problems = [];
        public List<string> Notes = [];
        public List<(string Path, string Text)> Files = [];
        public Dictionary<string, Dictionary<string, List<string>>> Marks = new(StringComparer.Ordinal);
    }

    /// 这份编出来的 json 旁边有没有同名的 .hints（有 = 它是编出来的，记号以这次编的为准，不再读它）。
    public static bool HasSource(string jsonFile) => File.Exists(Path.ChangeExtension(jsonFile, Ext));

    public static Built Run(string packDir, string pack, List<string> scripts)
    {
        var b = new Built();
        var dir = Path.Combine(packDir, Dir);
        var sources = !Directory.Exists(dir) ? [] : Directory.GetFiles(dir, "*" + Ext)
            .Where(f => f.EndsWith(Ext, StringComparison.OrdinalIgnoreCase)).OrderBy(f => f, StringComparer.OrdinalIgnoreCase).ToList();
        if (sources.Count == 0) return b;
        var at = "";
        try
        {
            var inp = new HintInputs { Pack = pack };
            foreach (var f in QuestFiles(packDir)) { at = f; AddQuests(inp, f); }
            foreach (var f in scripts) { at = f; AddTrader(inp, f); }
            var hints = new HintFile(inp);
            foreach (var f in sources) { at = f; hints.Add(Path.GetFileName(f), File.ReadAllLines(f, Utf8)); }
            b.Problems = hints.Errors.GroupBy(e => e.File).Select(g => (g.Key, g.OrderBy(e => e.Line).Select(e => Lang.At(e.Line) + e.Why).ToList())).ToList();
            b.Notes = hints.Notes;
            b.Files = hints.Files;
            b.Marks = hints.Marks;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { b.Failed = $"{Path.GetFileName(at)}: {e.Message}"; }
        return b;
    }

    /// 任务库的任务文件：跳过编出来的启动器（同编译器读任务的那几处）。
    internal static IEnumerable<string> QuestFiles(string packDir)
    {
        var dir = Path.Combine(packDir, "quests");
        return !Directory.Exists(dir) ? [] : Directory.GetFiles(dir, "*.json")
            .Where(f => !ScriptBuild.IsStarter(f)).OrderBy(f => f, StringComparer.OrdinalIgnoreCase);
    }

    /// 一份任务文件里每条任务的名字（QuestName）和它的目标（所有条件组的顶层条件）。写坏的（不是 JSON）跳过。
    static void AddQuests(HintInputs inp, string file)
    {
        JsonDocument doc;
        try { doc = JsonDocument.Parse(ScriptFiles.Json(file), ScriptFiles.LenientJson); }
        catch (JsonException) { return; }
        using (doc)
        {
            if (doc.RootElement.ValueKind != JsonValueKind.Object) return;
            foreach (var q in doc.RootElement.EnumerateObject().Where(q => q.Value.ValueKind == JsonValueKind.Object))
            {
                inp.AddQuest(q.Name, QuestKinds.Str(q.Value, "QuestName"));
                foreach (var cid in Conditions(q.Value)) inp.Owners.TryAdd(cid, q.Name);
            }
        }
    }

    /// 一条任务的目标 id：所有条件组（AvailableForStart / AvailableForFinish / Fail…）的顶层条件，照文件里的顺序。
    internal static IEnumerable<string> Conditions(JsonElement quest)
    {
        if (!quest.TryGetProperty("conditions", out var groups) || groups.ValueKind != JsonValueKind.Object) yield break;
        foreach (var list in groups.EnumerateObject().Where(g => g.Value.ValueKind == JsonValueKind.Array))
            foreach (var c in list.Value.EnumerateArray().Where(c => c.ValueKind == JsonValueKind.Object))
                if (QuestKinds.Str(c, "id") is { } cid) yield return cid;
    }

    /// 剧本名（= 商人 id = 文件名）和剧本 trader 行写的商人名都认。
    static void AddTrader(HintInputs inp, string dlgFile)
    {
        var script = Path.GetFileNameWithoutExtension(dlgFile);
        inp.Traders[script] = script;
        var name = new DlgParser().Parse(script, File.ReadAllLines(dlgFile, Utf8)).TraderName;
        if (name.Length > 0) inp.Traders.TryAdd(name, script);
    }
}
