using System.Text.Json;
using System.Text.Json.Nodes;

namespace VisitAPI.Quests;

/// 文案库：<任务库>\locales\<语言>.json（库里实际有哪些语言就读哪些，ch / en 永远在，见 Known），扁平的 key → 文本。
/// 任务 json 的 name / description / successMessageText 存的是 key、文字在这里；界面只让作者看见文字，key 由编辑器按「<任务id> <字段名>」惯例生成（同原版任务）。
public sealed class LocaleStore
{
    public Dictionary<string, JsonObject> Langs { get; } = new(StringComparer.OrdinalIgnoreCase);
    public string Dir { get; }

    /// 兜底的两种语言（库里没有也建出来），实际有哪些语言看 Langs.Keys。⚠️ SPT 的中文文件叫 ch.json 不是 zh.json，按文件名走，别改。
    public static readonly string[] Known = ["ch", "en"];

    /// locales\ 里实际存在的语言文件名（ch、en、jp、ru…）；不像语言代码的（zh-Hans.json 这种）照样读，由校验去点名。
    IEnumerable<string> OnDisk() =>
        Directory.Exists(Dir)
            ? Directory.GetFiles(Dir, "*.json").Select(f => Path.GetFileNameWithoutExtension(f))
                .Where(n => n.Length is > 0 and <= 7 && n.All(c => char.IsLetterOrDigit(c) || c == '-'))
            : [];

    public LocaleStore(string questDbDir) => Dir = Path.Combine(questDbDir, "locales");

    /// 读不动的语言文件：语言 → 原因；有内容时一律不许保存（见 SaveAll）。
    public Dictionary<string, string> Broken { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// 每种语言文件读入时的样式，写回照原样（见 JsonFile）。
    public Dictionary<string, JsonFile.Style> Styles { get; } = new(StringComparer.OrdinalIgnoreCase);

    public void Load()
    {
        Langs.Clear(); Broken.Clear(); Styles.Clear();
        foreach (var lang in Known.Concat(OnDisk()).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var p = Path.Combine(Dir, lang + ".json");
            if (!File.Exists(p)) { Langs[lang] = new JsonObject(); continue; }
            try
            {
                Langs[lang] = JsonPreserve.Parse(File.ReadAllText(p)) as JsonObject
                              ?? throw new InvalidDataException("not_object");
                Styles[lang] = JsonFile.Sniff(p);
            }
            catch (Exception e)
            {
                // ⚠️ 别「解析失败就当空对象」（一保存就清空作者整份文案）：记进 Broken、放个空占位，SaveAll 见 Broken 非空就拒写。
                Broken[lang] = e.Message;
                Langs[lang] = new JsonObject();
            }
        }
    }

    /// 取一条文案；键不存在或值不是字符串（脏数据）一律给 null，不抛。
    public string? Get(string lang, string? key) =>
        key != null && Langs.TryGetValue(lang, out var o)
        && o[key] is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;

    /// 把指定的语言放进 batch，Commit 时才落盘；内容没变的不写也不换备份、照原样式写（见 JsonFile，备份进 Backups）。
    /// 有一个语言文件读不动就整个拒写（回 false，一份都不放）：宁可让作者看见「文案文件坏了」，也不拿空对象覆盖几百条文案。
    public bool SaveAll(IEnumerable<string> langs, FileBatch batch)
    {
        if (Broken.Count > 0) return false;
        foreach (var lang in langs)
        {
            if (!Langs.TryGetValue(lang, out var obj)) continue;
            batch.Json(Path.Combine(Dir, lang + ".json"), obj, Styles.TryGetValue(lang, out var st) ? st : null);
        }
        return true;
    }
}
