using System.Text.Json;
using System.Text.Json.Nodes;

namespace VisitAPI.Quests;

/// 货架上的一份清单。Kind：single = 独占一份 assort.json；wtt = WTT 的多商人清单。
public sealed record AssortRef(string File, string Kind, string TraderKey, JsonObject Scheme);

/// 商人货架，两种写法都认：<db>\assort.json（一个模组一个商人，商人 id 在同目录 base.json）；
/// <db>\CustomAssortSchemes\*.json（WTT 约定，一份文件多个商人：{ "<商人id或名>": { items, barter_scheme, loyal_level_items } }）。
/// 整份文件装在 JsonObject 里，只动认识的键（同任务、bot 外观）。
public sealed class AssortStore
{
    public const string WttDir = "CustomAssortSchemes";

    /// 相对 db 的文件名（assort.json 或 CustomAssortSchemes/x.json）→ 整份文件。
    public Dictionary<string, JsonObject> Files { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, string> Broken { get; } = new(StringComparer.OrdinalIgnoreCase);
    /// 每份文件读入时的样式，写回照原样（见 JsonFile）。
    public Dictionary<string, JsonFile.Style> Styles { get; } = new(StringComparer.OrdinalIgnoreCase);

    public string Db { get; }
    public AssortStore(string modDbDir) => Db = modDbDir;

    public void Load()
    {
        Files.Clear(); Broken.Clear(); Styles.Clear();
        One("assort.json", Path.Combine(Db, "assort.json"));
        var dir = Path.Combine(Db, WttDir);
        if (!Directory.Exists(dir)) return;
        foreach (var f in Directory.GetFiles(dir, "*.json").OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
            One(WttDir + "/" + Path.GetFileName(f), f);
    }

    void One(string name, string path)
    {
        if (!File.Exists(path)) return;
        try
        {
            if (JsonPreserve.Parse(System.Text.Encoding.UTF8.GetString(JsonBytes.Read(path))) is not JsonObject o)
            { Broken[name] = "not_object"; return; }
            Files[name] = o;
            Styles[name] = JsonFile.Sniff(path);
        }
        catch (Exception e) { Broken[name] = e.Message; }
    }

    /// 把两种写法摊平成同一种视图；单商人那份的商人 id 从同目录 base.json 读，读不到留空（界面提示作者自己指一个）。
    public IEnumerable<AssortRef> All()
    {
        foreach (var (name, root) in Files.OrderBy(x => x.Key, StringComparer.OrdinalIgnoreCase))
        {
            if (name.Equals("assort.json", StringComparison.OrdinalIgnoreCase))
                yield return new AssortRef(name, "single", BaseTraderId(), root);
            else
                foreach (var kv in root)
                    if (kv.Value is JsonObject s) yield return new AssortRef(name, "wtt", kv.Key, s);
        }
    }

    /// 同目录 base.json 里的商人 id（单商人写法唯一能问到「这是谁的货架」的地方）。
    public string BaseTraderId() => BaseInfo(Db).Id;

    /// 模组 db 里那份 base.json 的 _id 和 avatar（货架认商人、头像接口找图都读它）；读不到就两个空串。
    public static (string Id, string Avatar) BaseInfo(string modDbDir)
    {
        var p = Path.Combine(modDbDir, "base.json");
        if (!File.Exists(p)) return ("", "");
        try
        {
            using var doc = JsonDocument.Parse(JsonBytes.Read(p));
            return (ReadOnlyJson.Str(doc.RootElement, "_id"), ReadOnlyJson.Str(doc.RootElement, "avatar"));
        }
        catch { return ("", ""); }
    }

    /// 货架里的根件（一格商品）：slotId == "hideout" 才是根，其余是装在容器里的子件。
    public static List<JsonObject> Roots(JsonObject scheme) =>
        Items(scheme).Where(i => ReadOnlyJson.Str(i, "slotId") == "hideout").ToList();

    public static List<JsonObject> Items(JsonObject scheme) =>
        (scheme["items"] as JsonArray)?.OfType<JsonObject>().ToList() ?? [];

    /// 把一份文件放进 batch，Commit 时才落盘；覆盖前留一代备份（见 Backups），没变不写、照原样式（见 JsonFile）。
    public void SaveFile(string name, FileBatch batch)
    {
        if (!Files.TryGetValue(name, out var obj)) return;
        var path = Path.Combine(Db, name.Replace('/', Path.DirectorySeparatorChar));
        batch.Json(path, obj, Styles.TryGetValue(name, out var st) ? st : null);
    }
}
