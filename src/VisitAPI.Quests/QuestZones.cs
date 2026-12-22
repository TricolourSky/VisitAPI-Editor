using System.Text.Json;
using static VisitAPI.Quests.ReadOnlyJson;   // Field / Str：取字段，全项目共用那一份（见 ReadOnlyJson）

namespace VisitAPI.Quests;

public sealed record QuestZone(string Id, string Type, string[] Locations, JsonElement Definition);
public sealed record QuestZoneCatalog(List<QuestZone> Zones, Dictionary<string, string> Broken);

/// 任务库 zones\*.json 里的区域定义，原样读；唯一的写路径是 Add（章节页「加一步」追加一个到达区域）。
public static class QuestZones
{
    static (string Key, QuestZoneCatalog Data)? _cache;
    static (string Key, IReadOnlySet<string>? Ids)? _stock;
    public static QuestZoneCatalog Scan(string questDb)
    {
        if (!QuestImages.Registers(questDb)) return new([], []);
        var dir = Path.Combine(questDb, "zones");
        var files = Directory.Exists(dir) ? Directory.GetFiles(dir, "*.json") : [];
        var key = ReadOnlyJson.Revision(files);
        if (_cache is { } cache && cache.Key == key) return cache.Data;
        var data = new QuestZoneCatalog([], new(StringComparer.OrdinalIgnoreCase));
        foreach (var file in files)
        {
            try
            {
                using var doc = JsonDocument.Parse(JsonBytes.Read(file), new() { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
                if (doc.RootElement.ValueKind != JsonValueKind.Array) throw new JsonException("zone file must contain an array");
                foreach (var zone in doc.RootElement.EnumerateArray())
                {
                    var id = Str(zone, "id");
                    if (id.Length == 0) continue; // 没 id 的不列（5.0 客户端也跳过）；没写地图的照列，Locations 空 = 每张图都算（同客户端 Zone.AppliesTo）
                    var maps = Strings(Field(zone, "locations")).ToArray();
                    var type = Str(zone, "type").ToLowerInvariant() == "placeitem" ? "placeitem" : "visit";
                    data.Zones.Add(new(id, type, maps, zone.Clone()));
                }
            }
            catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
            { data.Broken[Path.GetFileName(file)] = e.Message; }
        }
        _cache = (key, data);
        return data;
    }

    /// 章节「加一步：去某地踩点」：往任务库的 zones 文件追加一个到达区域；只在文末 ] 前插一段文字，作者写的别的区域、备注、排版一个字节不动。
    /// 续在作者自己的 zones 文件里按名字排第一的那份（见 AuthorFile，编出来的不算），一份都没有就新建 zones\<库文件夹名>.json；
    /// 写之前把拼好的全文再解析一遍，数目对不上（文件里有注释之类拼坏了）就不落盘。成了回 null，否则回错误码。
    public static string? Add(string questDb, string id, string map, double[] pos, double[] size)
    {
        if (!QuestImages.Registers(questDb)) return "not_visitapi_db";
        static bool Word(string s) => s.Length > 0 && s.All(c => char.IsAsciiLetterOrDigit(c) || c == '_');
        if (!Word(id) || !Word(map) || pos.Concat(size).Any(v => !double.IsFinite(v)) || size.Any(v => v <= 0)) return "bad_zone";
        if (Scan(questDb).Zones.Any(z => z.Id.Equals(id, StringComparison.OrdinalIgnoreCase))) return "zone_exists";
        var dir = Path.Combine(questDb, "zones");
        var path = AuthorFile(questDb, dir) ?? Path.Combine(dir, Path.GetFileName(questDb.TrimEnd('\\', '/')) + ".json");
        var text = File.Exists(path) ? File.ReadAllText(path) : "[\n]";
        static int Count(string json)
        {
            try { using var d = JsonDocument.Parse(json, new() { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip }); return d.RootElement.ValueKind == JsonValueKind.Array ? d.RootElement.GetArrayLength() : -1; }
            catch (JsonException) { return -1; }
        }
        var n = Count(text); var at = text.LastIndexOf(']');
        if (n < 0 || at < 0) return "zone_file_broken";
        static string N(double v) => Math.Round(v, 2).ToString(System.Globalization.CultureInfo.InvariantCulture);
        var head = text[..at].TrimEnd();
        var entry = $"  {{\n    \"id\": \"{id}\",\n    \"type\": \"visit\",\n    \"locations\": [\"{map}\"],\n"
            + $"    \"position\": {{ \"x\": {N(pos[0])}, \"y\": {N(pos[1])}, \"z\": {N(pos[2])} }},\n    \"rotation\": {{ \"x\": 0, \"y\": 0, \"z\": 0, \"w\": 1 }},\n"
            + $"    \"size\": {{ \"x\": {N(size[0])}, \"y\": {N(size[1])}, \"z\": {N(size[2])} }}\n  }}";
        var next = head + (n > 0 && !head.EndsWith(',') ? "," : "") + "\n" + entry + "\n]" + text[(at + 1)..];
        if (Count(next) != n + 1) return "zone_file_broken";
        TextFile.Write(path, next);
        _cache = null;
        return null;
    }

    /// 往哪份 zones 文件续写：作者自己的那些里按名字排第一的；一份都没有回 null（调用方新建 zones\<库文件夹名>.json）。
    /// ⚠️ 跳过编译产物（名字是 24 位十六进制的 zones\<剧本>.json，没清单时也认得出；和 editor-build.json 清单上的）：续在编出来的那份里，
    /// 保存即编译按字节比、整份重写，刚加的区域下次保存就没了。
    static string? AuthorFile(string questDb, string dir)
    {
        if (!Directory.Exists(dir)) return null;
        var built = VisitAPI.Script.ScriptBuild.Listed(questDb);
        return Directory.GetFiles(dir, "*.json")
            .Where(f => !VisitAPI.Script.ScriptSave.Hex24.IsMatch(Path.GetFileNameWithoutExtension(f)) && !built.Contains(Path.Combine("zones", Path.GetFileName(f))))
            .OrderBy(f => f, StringComparer.OrdinalIgnoreCase).FirstOrDefault();
    }

    public static IReadOnlySet<string>? StockReferences(string sptData)
    {
        if (sptData.Length == 0) return null;
        var files = new[] { "quests.json", "achievements.json", "customAchievements.json" }.Select(n => Path.Combine(sptData, "templates", n)).ToArray();
        var key = ReadOnlyJson.Revision(files);
        if (_stock is { } cache && cache.Key == key) return cache.Ids;
        var ids = new HashSet<string>(StringComparer.Ordinal); var loaded = false;
        foreach (var file in files)
        {
            using var doc = ReadOnlyJson.Read(file);
            if (doc == null) continue;
            loaded = true; Collect(doc.RootElement, ids);
        }
        _stock = (key, loaded ? ids : null);
        return _stock.Value.Ids;
    }

    static void Collect(JsonElement node, HashSet<string> ids)
    {
        if (node.ValueKind == JsonValueKind.Array) foreach (var child in node.EnumerateArray()) Collect(child, ids);
        if (node.ValueKind != JsonValueKind.Object) return;
        var type = Str(node, "conditionType");
        if (type == "VisitPlace") ids.UnionWith(Strings(Field(node, "target")));
        if (type is "LeaveItemAtLocation" or "PlaceBeacon")
        { ids.UnionWith(Strings(Field(node, "zoneId"))); ids.UnionWith(Strings(Field(node, "zoneIds"))); }
        foreach (var prop in node.EnumerateObject()) Collect(prop.Value, ids);
    }

    static IEnumerable<string> Strings(JsonElement node) => node.ValueKind == JsonValueKind.Array
        ? node.EnumerateArray().SelectMany(Strings) : node.ValueKind == JsonValueKind.String && node.GetString() is { Length: > 0 } text ? [text] : [];
}
