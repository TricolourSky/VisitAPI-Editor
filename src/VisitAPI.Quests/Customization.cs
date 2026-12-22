using System.Text.Json;

namespace VisitAPI.Quests;

/// 一个外观 id。Slot 是 bot appearance 里的分区名（head / body / hands / feet / voice），Source = spt / mod。
public sealed record LookRow(string Id, string Slot, string Source);

/// 外观目录 = SPT 自带（templates\customization.json，按 _parent 分成五类）+ 这个模组自己注册的（没有统一注册表，扫 WTT 的三个配置目录）。
/// BOT 外观校验拿它判「这个 id 存不存在、该放哪个分区」（表本身不发给网页，见 BotApi）。
public sealed class Customization
{
    /// SPT customization 的 _parent → bot appearance 的分区名。
    public static readonly Dictionary<string, string> SlotOfParent = new(StringComparer.Ordinal)
    {
        ["5cc0868e14c02e000c6bea68"] = "body",
        ["5cc0869814c02e000a4cad94"] = "feet",
        ["5cc086a314c02e000c6bea69"] = "hands",
        ["5cc085e214c02e000c6bea67"] = "head",
        ["5fc100cf95572123ae738483"] = "voice",
    };

    public static readonly string[] Slots = ["head", "body", "hands", "feet", "voice"];

    readonly string _sptDb, _modDb;
    List<LookRow>? _rows;
    string? _revision;

    public Customization(string sptDatabaseDir, string modDbDir)
    { _sptDb = sptDatabaseDir; _modDb = modDbDir; }

    public List<LookRow> Rows() => _rows ??= LoadSpt().Concat(ModLooks.Scan(_modDb)).ToList();

    public void Refresh()
    {
        var files = new[] { "CustomClothing", "CustomHeads", "CustomVoices" }.Select(d => Path.Combine(_modDb, d))
            .Where(Directory.Exists).SelectMany(d => Directory.GetFiles(d, "*.json", new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint }));
        var revision = ReadOnlyJson.Revision(files.Concat(new[] { Path.Combine(_sptDb, "templates", "customization.json") }));
        if (_revision == revision) return;
        _revision = revision; _rows = null;
    }

    /// SPT 那张原生外观表读到了没有；⚠️ 校验必须看它：读不到时每个原生 id 都会被判成「不存在」，全是假警报。
    public bool HasSpt => Rows().Any(r => r.Source == "spt");

    /// id → 它属于哪个分区（校验「把头的 id 填进身体区」要用）。
    public Dictionary<string, string> SlotById()
    {
        var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var r in Rows()) d[r.Id] = r.Slot;
        return d;
    }

    /// SPT 自带的那份：只要 id 和分区（中英名没人读，不解析全局文案）。
    List<LookRow> LoadSpt()
    {
        var list = new List<LookRow>();
        var p = Path.Combine(_sptDb, "templates", "customization.json");
        if (!File.Exists(p)) return list;
        using var doc = ReadOnlyJson.Read(p);
        if (doc?.RootElement.ValueKind != JsonValueKind.Object) return list;
        foreach (var e in doc.RootElement.EnumerateObject())
        {
            if (e.Value.ValueKind != JsonValueKind.Object) continue;
            if (!SlotOfParent.TryGetValue(ReadOnlyJson.Str(e.Value, "_parent"), out var slot)) continue;
            list.Add(new LookRow(e.Name, slot, "spt"));
        }
        return list;
    }
}
