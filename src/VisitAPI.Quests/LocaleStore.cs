using System.Text.Json;
using System.Text.Json.Nodes;

namespace VisitAPI.Quests;

/// <summary>
/// 文案库：<c>db\locales\&lt;语言&gt;.json</c>（库里实际有哪些语言就读哪些，ch / en 永远在，见下面 Known），扁平的 key → 文本。
///
/// 任务 json 里的 name / description / successMessageText 存的都是 <b>key</b>，真正的文字在这里。
/// 作者不该被迫理解这层间接 —— 界面上只让他看见文字，key 由编辑器按
/// <c>"&lt;任务id&gt; &lt;字段名&gt;"</c> 的惯例自动生成（这是原版任务用的同一套惯例）。
/// </summary>
public sealed class LocaleStore
{
    public Dictionary<string, JsonObject> Langs { get; } = new(StringComparer.OrdinalIgnoreCase);
    public string Dir { get; }

    /// <summary>SPT 的中文文件叫 ch.json 不是 zh.json，这里统一按文件名走，别自作聪明改。
    /// 这两种是**兜底**（库里没有也建出来）；实际有哪些语言看 <see cref="Langs"/>.Keys——
    /// 10-16 SORA 的包带 jp / ru，以前只读 ch / en，日俄在编辑器里看不见也改不了。</summary>
    public static readonly string[] Known = ["ch", "en"];

    /// <summary>locales\ 里实际存在的语言文件名（ch、en、jp、ru…）；文件名长得不像语言代码（.bak 之类不算 .json，但 zh-Hans.json 这种还是会进来）照样读，由校验去点名。</summary>
    IEnumerable<string> OnDisk() =>
        Directory.Exists(Dir)
            ? Directory.GetFiles(Dir, "*.json").Select(f => Path.GetFileNameWithoutExtension(f))
                .Where(n => n.Length is > 0 and <= 7 && n.All(c => char.IsLetterOrDigit(c) || c == '-'))
            : [];

    public LocaleStore(string questDbDir) => Dir = Path.Combine(questDbDir, "locales");

    /// <summary>读不动的语言文件：语言 → 原因。有内容时一律不许保存，见 <see cref="SaveAll"/>。</summary>
    public Dictionary<string, string> Broken { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>每种语言文件读入时的样式，写回照原样（见 JsonFile）。</summary>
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
                // 绝不能"解析失败就当空对象" —— 那样一保存就把作者整份文案清空了。
                // 记下来、放个空的占位，SaveAll 会因为 Broken 非空而拒绝写盘。
                Broken[lang] = e.Message;
                Langs[lang] = new JsonObject();
            }
        }
    }

    /// <summary>取一条文案。键不存在、或值不是字符串（脏数据），一律给 null，不许抛。</summary>
    public string? Get(string lang, string? key) =>
        key != null && Langs.TryGetValue(lang, out var o)
        && o[key] is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;

    /// <summary>
    /// 只写指定的语言（不传就全写）。内容没变的不写也不换备份、照原样式写（见 JsonFile；备份进 Backups，不在文件旁边）。
    /// 有任何一个语言文件读不动就整个拒写 —— 宁可让用户看见"文案文件坏了"，
    /// 也不能拿一份空对象去覆盖人家几百条文案。
    /// </summary>
    public bool SaveAll(IEnumerable<string>? langs = null, FileBatch? batch = null)
    {
        if (Broken.Count > 0) return false;
        var ownBatch = batch == null;
        batch ??= new FileBatch();
        foreach (var lang in langs ?? Langs.Keys.ToList())
        {
            if (!Langs.TryGetValue(lang, out var obj)) continue;
            batch.Json(Path.Combine(Dir, lang + ".json"), obj, Styles.TryGetValue(lang, out var st) ? st : null);
        }
        if (ownBatch) batch.Commit();
        return true;
    }
}
