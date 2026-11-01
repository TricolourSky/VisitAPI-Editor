using System.Text.Json;
using System.Text.Json.Nodes;

namespace VisitAPI.Quests;

/// <summary>
/// 任务库：<c>db\quests\*.json</c>，每个文件是 <c>{ "&lt;24位id&gt;": { …任务… } }</c>。
///
/// **故意不做强类型模型。** SPT 的 Quest 记录带 [JsonExtensionData]，真实文件里有一堆
/// 我们不认识也不该动的字段（arenaLocations / gameModes / templateId …）。
/// 反序列化成 C# 类再序列化回去，任何没建模的字段都会被静默丢掉 ——
/// 这和 .dlg 那边"注释必须原样吐回"是同一条原则：**我们只改自己认识的东西，别的原样搬运。**
/// 所以全程 JsonNode，改哪个键动哪个键。
/// </summary>
public sealed class QuestStore
{
    /// <summary>文件名（不含目录） → 整份文件的 JSON。</summary>
    public Dictionary<string, JsonObject> Files { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>任务 id → 它住在哪个文件里。界面要显示"这个任务来自哪个文件"。</summary>
    public Dictionary<string, string> Owner { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// 读不动的文件：文件名 → 出错原因。
    /// **一定要报出来。** 第一版是 <c>continue</c> 悄悄跳过，那样用户看到的是"我的任务不见了"，
    /// 而不是"这个文件的 JSON 写错了" —— 后者五秒能修，前者能查一晚上。
    /// </summary>
    public Dictionary<string, string> Broken { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>每份文件读入时的样式（换行/缩进/BOM），写回照原样，见 <see cref="JsonFile"/>。</summary>
    public Dictionary<string, JsonFile.Style> Styles { get; } = new(StringComparer.OrdinalIgnoreCase);

    public string Dir { get; }

    public QuestStore(string questDbDir) => Dir = Path.Combine(questDbDir, "quests");

    public void Load()
    {
        Files.Clear(); Owner.Clear(); Broken.Clear(); Styles.Clear();
        if (!Directory.Exists(Dir)) return;
        foreach (var f in Directory.GetFiles(Dir, "*.json").OrderBy(x => x))
        {
            var name = Path.GetFileName(f);
            try
            {
                if (JsonPreserve.Parse(File.ReadAllText(f)) is not JsonObject obj)
                { Broken[name] = "not_object"; continue; }    // 顶层得是 { "<id>": {...} }
                Files[name] = obj;
                Styles[name] = JsonFile.Sniff(f);
                foreach (var kv in obj) Owner[kv.Key] = name;
            }
            catch (Exception e) { Broken[name] = e.Message; }
        }
    }

    /// <summary>所有任务，按文件名再按 id 排，顺序稳定 —— 界面上的列表不该每次刷新都乱跳。</summary>
    public IEnumerable<(string Id, string File, JsonObject Quest)> All() =>
        Files.OrderBy(kv => kv.Key, StringComparer.OrdinalIgnoreCase)
             .SelectMany(kv => kv.Value
                 .Where(q => q.Value is JsonObject)
                 .Select(q => (q.Key, kv.Key, (JsonObject)q.Value!)));

    /// <summary>
    /// 写回一个文件。覆盖前留一代备份（进编辑器的备份文件夹，见 Backups —— 和 .dlg 那边同一条规矩）；内容没变就不写也不换备份、照原样式写、先 .tmp 再顶上（见 JsonFile）。
    ///
    /// **空对象 = 把这份文件删掉。** 界面把"这个文件里的任务被删光了"表达成一个 <c>{}</c>，
    /// 服务端不能照着写下去：那样 <c>db\quests</c> 里会攒一堆空文件，SPT 的加载器还得每个都读一遍。
    /// 删之前照样留一代备份，删错了能在还原页捡回来。
    /// </summary>
    public void SaveFile(string name, FileBatch? batch = null)
    {
        if (!Files.TryGetValue(name, out var obj)) return;
        var ownBatch = batch == null;
        batch ??= new FileBatch();
        var path = Path.Combine(Dir, name);
        if (obj.Count == 0)
        {
            batch.Delete(path);
            if (ownBatch) batch.Commit();
            Files.Remove(name);
            foreach (var id in Owner.Where(kv => kv.Value == name).Select(kv => kv.Key).ToList()) Owner.Remove(id);
            return;
        }
        batch.Json(path, obj, Styles.TryGetValue(name, out var st) ? st : null);
        if (ownBatch) batch.Commit();
    }
}
