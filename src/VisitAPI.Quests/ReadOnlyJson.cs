using System.Text.Json;
using System.Text.Json.Nodes;

namespace VisitAPI.Quests;

/// 只读 JSON 的几个小工具，全项目共用这一份：读文件、算指纹、取字段；取不到一律给空值、不抛（脏数据不该让整页 500）。
public static class ReadOnlyJson
{
    public static JsonDocument? Read(string path)
    {
        try { return JsonDocument.Parse(JsonBytes.Read(path)); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException) { return null; }
    }

    /// 一组文件的指纹（完整路径 + 大小 + 修改时间，不在的记 missing）：缓存拿它判「盘上变没变」。只看文件，给目录永远是 missing。
    public static string Revision(IEnumerable<string> paths) => string.Join("\n", paths.Order(StringComparer.OrdinalIgnoreCase).Select(path =>
    {
        var file = new FileInfo(path);
        return Path.GetFullPath(path) + "|" + (file.Exists ? file.Length + "|" + file.LastWriteTimeUtc.Ticks : "missing");
    }));

    /// 对象里的一个字段；本身不是对象、没有这个键 → default（ValueKind = Undefined）。
    public static JsonElement Field(JsonElement node, string key) =>
        node.ValueKind == JsonValueKind.Object && node.TryGetProperty(key, out var value) ? value : default;

    /// 对象里的一个字符串字段；本身不是对象、没有、不是字符串 → 空串。
    public static string Str(JsonElement node, string key) =>
        Field(node, key) is { ValueKind: JsonValueKind.String } value ? value.GetString() ?? "" : "";

    /// 同上，JsonObject 版（任务 / 货架这些要改的 json）：对象本身为 null、字段缺失、是数字、是对象，一律空串。
    public static string Str(JsonObject? o, string key) =>
        o?[key] is JsonValue v && v.TryGetValue<string>(out var s) ? s : "";

    static readonly JsonDocumentOptions Lenient = new() { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip };

    /// 一份扁平文案（键 → 文本：SPT 的 locales\global、模组的 CustomLocales、内容包的 locales）读成字典；没有、读不动、写坏了一律当空表；lenient = 允许注释和尾逗号（模组手写的文件）。
    /// ⚠️ 用 JsonDocument 不用 JsonObject：这些文件里有只差大小写的重复键，JsonObject 会直接抛；TryAdd 保留先出现的那个。
    public static Dictionary<string, string> Locale(string path, bool lenient = false)
    {
        var d = new Dictionary<string, string>(StringComparer.Ordinal);
        if (!File.Exists(path)) return d;
        try
        {
            using var doc = JsonDocument.Parse(JsonBytes.Read(path), lenient ? Lenient : default);
            foreach (var e in doc.RootElement.EnumerateObject())
                if (e.Value.ValueKind == JsonValueKind.String) d.TryAdd(e.Name, e.Value.GetString()!);
        }
        catch { }
        return d;
    }
}
