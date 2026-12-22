using System.Text.Json;
using static VisitAPI.Quests.ReadOnlyJson;   // Field / Str：取字段，全项目共用那一份（见 ReadOnlyJson）

namespace VisitAPI.Quests;

public sealed record NativeQuestLink(string File, string Element, string Line, string Action, string QuestId);
public sealed record NativeDialogueReport(List<NativeQuestLink> Links, Dictionary<string, string> Broken, List<NativeDialogueElement>? Elements = null);
/// 包里的一段原生对话（聊天邀请「回复时打开哪段」挑它用）：商人 + 第一句的中英文当名字。
public sealed record NativeDialogueElement(string Id, string Trader, string Zh, string En);

/// 内容包 dialogue\*.json（服务端 DialogueInjector 灌进原生对话表的那份）的只读索引：段落全列；接 / 交行只算手放进去的文件 ——
/// 编出来的（文件名是 24 位商人 id，编译器只编这种名字的剧本）就是剧本本身，剧本那边（DlgLinks）已经算过。
public static class NativeDialogues
{
    // 原版 1.3.5 对话表里出现的条件 / 动作类型都在这两张表里（12-11 数过：条件 12 种、动作 13 种；SelectQuest 原版没用到）
    static readonly HashSet<string> Conditions = new(["VariableValue", "QuestStatus", "TraderReputation",
        "QuestConditionStatus", "HasNewQuests", "MainLogicalGroup", "LogicalSubGroup", "HasItemForHandover",
        "ServiceAvailable", "CurrentTrader", "CompletableItem", "HasFreeSpecialSlot"]);
    static readonly HashSet<string> Actions = new(["SetVariable", "DiaryNote", "SwitchDialog", "QuitAction",
        "TradingScreenAction", "QuestsScreenAction", "SwitchQuestDialog", "SelectQuest", "AcceptQuest",
        "HandoverItem", "FinishQuest", "PlayerReward", "SelectSubService", "PurchaseService"]);
    static (string Key, NativeDialogueReport Report)? _cache;

    /// sptData = SPT 的 database 目录：和原版对话 id 撞了的那段跳过（空串 = 没有 SPT 数据，不比）。
    public static NativeDialogueReport Scan(string questDb, string sptData)
    {
        if (!QuestImages.Registers(questDb)) return new([], []);
        var dir = Path.Combine(questDb, "dialogue");
        // 和服务端同一个先后（按文件名）：同一个 id 在两份里时先读到的算
        var files = Directory.Exists(dir) ? Directory.GetFiles(dir, "*.json").Order(StringComparer.OrdinalIgnoreCase).ToArray() : [];
        var stock = Path.Combine(sptData, "templates", "dialogue.json");
        var key = ReadOnlyJson.Revision(files.Append(stock));
        if (_cache is { } cache && cache.Key == key) return cache.Report;
        var ids = StockIds(stock);
        var report = new NativeDialogueReport([], new(StringComparer.OrdinalIgnoreCase), []);
        foreach (var file in files)
        {
            var compiled = VisitAPI.Script.ScriptSave.Hex24.IsMatch(Path.GetFileNameWithoutExtension(file));
            try
            {
                using var doc = JsonDocument.Parse(JsonBytes.Read(file));
                var elements = Field(doc.RootElement, "elements");
                if (elements.ValueKind != JsonValueKind.Array) throw new JsonException("elements must be an array");
                foreach (var element in elements.EnumerateArray())
                {
                    var id = Str(element, "Id");
                    if (!QuestValidator.IsMongoId(id) || !ids.Add(id)) continue;
                    if (!compiled) Collect(element, Path.GetFileName(file), report.Links);
                    report.Elements!.Add(new(id, Str(element, "Trader"), FirstLine(element, "ch"), FirstLine(element, "en")));
                }
            }
            catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
            { report.Broken[Path.GetFileName(file)] = e.Message; }
        }
        _cache = (key, report);
        return report;
    }

    /// 一段对话里的接 / 交：条件或动作里有原版没有的类型的那一行不算（游戏不认这种类型，宁可不算）。
    static void Collect(JsonElement element, string file, List<NativeQuestLink> links)
    {
        var lines = Field(element, "Lines");
        if (lines.ValueKind != JsonValueKind.Array) return;
        foreach (var line in lines.EnumerateArray())
        {
            var actions = Field(line, "Actions");
            if (Unsupported(Field(line, "Trigger"), Conditions) || Unsupported(actions, Actions)) continue;
            if (actions.ValueKind != JsonValueKind.Array) continue;
            foreach (var action in actions.EnumerateArray())
                if (Str(action, "type") is "AcceptQuest" or "FinishQuest" && QuestValidator.IsMongoId(Str(action, "questId")))
                    links.Add(new(file, Str(element, "Id"), Str(line, "Id"), Str(action, "type"), Str(action, "questId")));
        }
    }

    static bool Unsupported(JsonElement node, HashSet<string> allowed)
    {
        if (node.ValueKind == JsonValueKind.Array) return node.EnumerateArray().Any(n => Unsupported(n, allowed));
        if (node.ValueKind != JsonValueKind.Object) return false;
        return Str(node, "type") is { Length: > 0 } type && !allowed.Contains(type)
            || Unsupported(Field(node, "Conditions"), allowed);
    }

    static (string Key, HashSet<string> Set)? _addon;

    /// 能加话的原版商人：base.json 的 mainDialogue 那段原版对话里有嵌入任务对话的占位行（SwitchQuestDialog），按原版数据现查、按文件指纹缓存。
    public static IReadOnlySet<string> AddonTraders(string sptData)
    {
        var dir = Path.Combine(sptData, "traders");
        var bases = sptData.Length > 0 && Directory.Exists(dir) ? Directory.GetDirectories(dir).Select(d => Path.Combine(d, "base.json")).ToList() : [];
        var stock = Path.Combine(sptData, "templates", "dialogue.json");
        var key = ReadOnlyJson.Revision(bases.Append(stock));
        if (_addon is { } c && c.Key == key) return c.Set;
        var entry = new Dictionary<string, string>(StringComparer.Ordinal);   // 入口对话 id → 商人 id
        foreach (var b in bases)
        {
            using var doc = ReadOnlyJson.Read(b);
            if (doc != null && Str(doc.RootElement, "mainDialogue") is { Length: > 0 } main)
                entry[main] = Str(doc.RootElement, "_id") is { Length: > 0 } id ? id : Path.GetFileName(Path.GetDirectoryName(b)!);
        }
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using (var all = ReadOnlyJson.Read(stock))
            if (all != null && Field(all.RootElement, "elements") is { ValueKind: JsonValueKind.Array } elements)
                foreach (var e in elements.EnumerateArray())
                    if (entry.TryGetValue(Str(e, "Id"), out var trader) && HasEmbedLine(e)) set.Add(trader);
        _addon = (key, set);
        return set;
    }

    /// 这段对话里有没有「嵌入任务对话」的占位行（动作里有 SwitchQuestDialog）
    static bool HasEmbedLine(JsonElement element) =>
        Field(element, "Lines") is { ValueKind: JsonValueKind.Array } lines && lines.EnumerateArray().Any(l =>
            Field(l, "Actions") is { ValueKind: JsonValueKind.Array } acts && acts.EnumerateArray().Any(a => Str(a, "type") == "SwitchQuestDialog"));

    static HashSet<string> StockIds(string path)
    {
        using var doc = ReadOnlyJson.Read(path);
        var elements = doc == null ? default : Field(doc.RootElement, "elements");
        return elements.ValueKind == JsonValueKind.Array
            ? elements.EnumerateArray().Select(e => Str(e, "Id")).ToHashSet(StringComparer.Ordinal) : new(StringComparer.Ordinal);
    }

    /// 对话自带的 localization.<语言> 里第一句（「文案键 → 句子」），当这段对话的名字；没有就空串
    static string FirstLine(JsonElement element, string lang)
    {
        var table = Field(Field(element, "localization"), lang);
        if (table.ValueKind != JsonValueKind.Object) return "";
        foreach (var p in table.EnumerateObject()) if (p.Value.ValueKind == JsonValueKind.String && p.Value.GetString() is { Length: > 0 } s) return s;
        return "";
    }
}
