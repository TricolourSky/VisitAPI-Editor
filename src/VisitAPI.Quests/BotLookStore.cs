using System.Text.Json;
using System.Text.Json.Nodes;

namespace VisitAPI.Quests;

/// bot 外观库：<模组db>\CustomBotLoadouts\<bot类型>.json。
/// ⚠️ 文件名就是 bot 类型（WTT 拿它直接查 bot 表，表的 key 全小写）：写错或大小写不对 WTT 只 logger.Error 一句就跳过，服务端不报错。
/// 整份文件装在 JsonObject 里、只动 appearance：同一份文件还可能有 chances / inventory（WTT 支持、编辑器不编），反序列化成强类型写回会丢掉。
public sealed class BotLookStore
{
    /// 文件名（含 .json）→ 整份文件。
    public Dictionary<string, JsonObject> Files { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// 读不动的文件：文件名 → 原因（必须报出来，不然作者看到的是「我的配置不见了」）。
    public Dictionary<string, string> Broken { get; } = new(StringComparer.OrdinalIgnoreCase);
    /// 每份文件读入时的样式，写回照原样（见 JsonFile）。
    public Dictionary<string, JsonFile.Style> Styles { get; } = new(StringComparer.OrdinalIgnoreCase);

    public string Dir { get; }

    public BotLookStore(string modDbDir) => Dir = Path.Combine(modDbDir, "CustomBotLoadouts");

    public void Load()
    {
        Files.Clear(); Broken.Clear(); Styles.Clear();
        if (!Directory.Exists(Dir)) return;
        foreach (var f in Directory.GetFiles(Dir, "*.json").OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
        {
            var name = Path.GetFileName(f);
            try
            {
                if (JsonPreserve.Parse(System.Text.Encoding.UTF8.GetString(JsonBytes.Read(f))) is not JsonObject o)
                { Broken[name] = "not_object"; continue; }
                Files[name] = o;
                Styles[name] = JsonFile.Sniff(f);
            }
            catch (Exception e) { Broken[name] = e.Message; }
        }
    }

    /// bot 类型名（= 去掉 .json 的文件名）。
    public static string TypeOf(string fileName) => Path.GetFileNameWithoutExtension(fileName);

    /// 某个 bot 某个分区的 id → 权重；没有就返回空表。
    public static Dictionary<string, double> Slot(JsonObject file, string slot)
    {
        var d = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        if (file["appearance"] is not JsonObject appearance || appearance[slot] is not JsonObject o) return d;
        foreach (var kv in o)
            if (kv.Value is JsonValue v && v.TryGetValue<double>(out var w)) d[kv.Key] = w;
        return d;
    }

    /// 把一个文件放进 batch，Commit 时才落盘；覆盖前留一代备份（见 Backups），没变不写、照原样式（见 JsonFile）。
    /// 空的 appearance = 把这份文件删掉（留着一个什么都不改的文件只会让 WTT 白读一遍）。
    public void SaveFile(string name, FileBatch batch)
    {
        if (!Files.TryGetValue(name, out var obj)) return;
        var path = Path.Combine(Dir, name);
        if (IsEmpty(obj))
        {
            batch.Delete(path);
            Files.Remove(name);
            return;
        }
        batch.Json(path, obj, Styles.TryGetValue(name, out var st) ? st : null);
    }

    /// 整份文件除了空的 appearance 之外什么都没有。
    static bool IsEmpty(JsonObject o)
    {
        foreach (var kv in o)
        {
            if (kv.Key != "appearance") return false;           // 还有 chances / inventory，不能删
            if (kv.Value is not JsonObject ap || ap.Any(s => s.Value is not JsonObject j || j.Count > 0)) return false;
        }
        return true;
    }
}
