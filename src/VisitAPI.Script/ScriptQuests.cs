using System.Text.Json;
using VisitAPI.Compiler;

namespace VisitAPI.Script;

/// 触发点卡要知道的任务分类：是不是一章 / 章节任务、「完成任务」会走哪条路、任务自己的「到达」目标。
/// 判法用编译器那一份（QuestKinds），读的也是编译器读的那些文件（内容包 quests\，跳过编出来的启动器），所以卡上说的就是存盘编出来的样子。只给人看，不拦保存。
public static class ScriptQuests
{
    /// 一条任务的分类。Real = 除了「对话即目标」的变量、前置任务和占位的到达点（visitapi_…），还有没有真目标（杀敌、交东西、去某处…）；
    /// Visit = 任务自己的「到达某处」目标 [任务上显示的那条目标的 id, 指着的区域名]；
    /// Hand = 交东西的条件有几个（0 = 选项上的 handover 编不出原生动作，编译器只警告；选项卡判「一行两个任务动作」要用）。
    public sealed record Kind(bool Chapter, bool ChapterTask, bool HandIn, bool Real, List<string[]> Visit, int Hand);

    public static Dictionary<string, Kind> Kinds(string packDir)
    {
        var doc = new DlgDocument { QuestData = Load(Path.Combine(packDir, "quests")) };
        var all = new Dictionary<string, Kind>(StringComparer.OrdinalIgnoreCase);
        foreach (var (id, q) in doc.QuestData)
        {
            // 形状怪的任务（条件不是对象、target 是数字…）判不动就跳过这一条，别的照给；卡上对它按「查不到」说
            try
            {
                all[id] = new Kind(QuestKinds.IsChapter(q), QuestKinds.IsChapterTask(doc, id), QuestKinds.IsHandIn(doc, id), HasReal(q), Visits(q),
                    QuestKinds.HandoverConditions(doc, id).Count);
            }
            catch (Exception e) when (e is InvalidOperationException or KeyNotFoundException or IndexOutOfRangeException) { }
        }
        return all;
    }

    /// 同编译器 Build.LoadQuests：`{ "任务id": {…} }`，一个文件几条；读不动的（坏 JSON、被占用、没权限）跳过；
    /// 编出来的启动器（`24 位商人 id_starter.json`，ScriptBuild.IsStarter）不算，作者自己起名的 `xxx_starter.json` 照读。
    static Dictionary<string, JsonElement> Load(string dir)
    {
        var all = new Dictionary<string, JsonElement>(StringComparer.OrdinalIgnoreCase);
        if (!Directory.Exists(dir)) return all;
        foreach (var file in Directory.GetFiles(dir, "*.json").OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
        {
            if (ScriptBuild.IsStarter(file)) continue;
            try
            {
                using var d = JsonDocument.Parse(ScriptFiles.Json(file), ScriptFiles.LenientJson);
                if (d.RootElement.ValueKind != JsonValueKind.Object) continue;
                foreach (var p in d.RootElement.EnumerateObject())
                    if (p.Value.ValueKind == JsonValueKind.Object) all[p.Name] = p.Value.Clone();
            }
            catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException) { }
        }
        return all;
    }

    /// 任务的完成条件，外层一条带着它计数器里面的几条（目标常常包在 CounterCreator 里）。
    static IEnumerable<(JsonElement Top, JsonElement Cond)> Conds(JsonElement q)
    {
        if (!q.TryGetProperty("conditions", out var cs) || !cs.TryGetProperty("AvailableForFinish", out var aff) || aff.ValueKind != JsonValueKind.Array)
            yield break;
        foreach (var c in aff.EnumerateArray())
        {
            yield return (c, c);
            if (c.TryGetProperty("counter", out var counter) && counter.TryGetProperty("conditions", out var inner) && inner.ValueKind == JsonValueKind.Array)
                foreach (var x in inner.EnumerateArray()) yield return (c, x);
        }
    }

    /// 「到达某处」目标（同 QuestKinds.VisitTargets）：记外层那条的 id —— 任务页和游戏里显示的是它。
    static List<string[]> Visits(JsonElement q) =>
        Conds(q).Where(x => QuestKinds.Str(x.Cond, "conditionType") == "VisitPlace" && QuestKinds.TargetOf(x.Cond) != null)
            .Select(x => new[] { QuestKinds.Str(x.Top, "id") ?? "", QuestKinds.TargetOf(x.Cond)! }).ToList();

    /// 有没有真目标：判法就是编译器那一份（QuestKinds.IsRealObjective）；计数器外壳本身不算，看它里面那几条（Conds 已经拆开了）。
    static bool HasReal(JsonElement q) =>
        Conds(q).Any(x => QuestKinds.Str(x.Cond, "conditionType") != "CounterCreator" && QuestKinds.IsRealObjective(x.Cond));
}
