using System.Text.Json;
using System.Text.Json.Nodes;
using VisitAPI.Script;

namespace VisitAPI.Quests;

/// 任务库：<任务库>\quests\*.json，每个文件是 { "<24位id>": { …任务… } }。
/// ⚠️ 故意不做强类型模型：SPT 的 Quest 记录带 [JsonExtensionData]，真实文件里有一堆不认识也不该动的字段（arenaLocations / gameModes / templateId …），
/// 反序列化成类再写回会静默丢掉；全程 JsonNode，只改认识的键、别的原样搬运。
public sealed class QuestStore
{
    /// 文件名（不含目录）→ 整份文件的 JSON。
    public Dictionary<string, JsonObject> Files { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// 任务 id → 它住在哪个文件里（界面要显示「这个任务来自哪个文件」）。
    public Dictionary<string, string> Owner { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// 读不动的文件：文件名 → 出错原因。一定要报出来：悄悄跳过的话作者看到的是「我的任务不见了」，而不是「这个文件的 JSON 写错了」。
    public Dictionary<string, string> Broken { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// 每份文件读入时的样式（换行 / 缩进 / BOM），写回照原样（见 JsonFile）。
    public Dictionary<string, JsonFile.Style> Styles { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// 编译器编出来的启动器任务（quests\<24 位商人 id>_starter.json，保存即编译每次重写；认法见 ScriptBuild.IsStarter）的 id，只读。
    /// 启动器不是作者的任务：不进 Files / Owner（任务页不列、改不了，改了下次编译也被盖掉；它变了也不让任务页的快照过期），和编译器 Build.LoadQuests 同一个口径；
    /// 只给校验认「前置 / startAfter 指着它」不算找不到。作者自己起名的 xxx_starter.json 是普通任务文件，照常读。
    public HashSet<string> StarterIds { get; } = new(StringComparer.OrdinalIgnoreCase);

    public string Dir { get; }

    public QuestStore(string questDbDir) => Dir = Path.Combine(questDbDir, "quests");

    public void Load()
    {
        Files.Clear(); Owner.Clear(); Broken.Clear(); Styles.Clear(); StarterIds.Clear();
        if (!Directory.Exists(Dir)) return;
        foreach (var f in Directory.GetFiles(Dir, "*.json").OrderBy(x => x))
        {
            var name = Path.GetFileName(f);
            if (ScriptBuild.IsStarter(name)) { ReadStarterIds(f); continue; }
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

    /// 启动器文件只读顶层的键（任务 id）；读不动就算了（它是编出来的，下次保存即编译会重写，不报 broken_file）。
    void ReadStarterIds(string file)
    {
        using var doc = ReadOnlyJson.Read(file);
        if (doc?.RootElement.ValueKind == JsonValueKind.Object)
            foreach (var p in doc.RootElement.EnumerateObject()) StarterIds.Add(p.Name);
    }

    /// 所有任务，按文件名再按 id 排（顺序稳定，界面列表不会每次刷新都乱跳）。
    public IEnumerable<(string Id, string File, JsonObject Quest)> All() =>
        Files.OrderBy(kv => kv.Key, StringComparer.OrdinalIgnoreCase)
             .SelectMany(kv => kv.Value
                 .Where(q => q.Value is JsonObject)
                 .Select(q => (q.Key, kv.Key, (JsonObject)q.Value!)));

    /// 把一个文件放进 batch，Commit 时才落盘（几份文件一起成功或一起退回，见 FileBatch）；覆盖前留一代备份（见 Backups），没变不写不换备份、照原样式（见 JsonFile）。
    /// 空对象 = 把这份文件删掉（界面把「这个文件里的任务删光了」表达成 {}，照写会攒一堆空文件）；删之前照样留一代备份，删错了能在还原页捡回来。
    public void SaveFile(string name, FileBatch batch)
    {
        if (!Files.TryGetValue(name, out var obj)) return;
        var path = Path.Combine(Dir, name);
        if (obj.Count == 0)
        {
            batch.Delete(path);
            Files.Remove(name);
            foreach (var id in Owner.Where(kv => kv.Value == name).Select(kv => kv.Key).ToList()) Owner.Remove(id);
            return;
        }
        batch.Json(path, obj, Styles.TryGetValue(name, out var st) ? st : null);
    }
}
