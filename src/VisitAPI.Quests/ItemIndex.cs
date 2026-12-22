using System.Text.Json;

namespace VisitAPI.Quests;

/// 一个槽位。Max 只有弹药盒那种堆叠槽才有意义（其余是 0）。
public sealed record SlotDef(string Name, bool Required, int Max, HashSet<string> Filter);

/// 物品模板里用得上的那一小撮字段：Stack = StackSlots（弹药盒，买了必须带货）；Mods = Slots + Chambers + Cartridges
/// （能挂子件的其余槽位，空着正常，原版就卖空弹匣）；W / H = 物品在背包里占几格（货架预览照这个铺）。
public sealed record ItemDef(string Id, string Name, string Parent,
                             List<SlotDef> Stack, List<SlotDef> Mods, int W, int H);

/// templates\items.json 的瘦身索引（那个文件约 18.7 MB，整解要几秒，只抽用得上的字段并缓存）。货架校验「弹药盒只写盒子不写弹，
/// 玩家买到空盒、服务端不报错」只有它答得出：要知道这个 tpl 有没有堆叠槽、能装什么、装几发。
public sealed class ItemIndex
{
    readonly string _db, _eft;
    Dictionary<string, ItemDef>? _map;
    string? _revision;
    /// eftRoot 给了就把模组离线注册的物品也认进来（见 ModItems）；空串 = 只有原版
    public ItemIndex(string databaseDir, string eftRoot = "") { _db = databaseDir; _eft = eftRoot; }

    public bool Ok => Map().Count > 0;

    public Dictionary<string, ItemDef> Map() => _map ??= Load();

    public void Refresh()
    {
        var revision = ReadOnlyJson.Revision([Path.Combine(_db, "templates", "items.json")]) + ModItems.Revision(_eft);
        if (_revision != revision) { _map = null; _revision = revision; }
    }

    public ItemDef? Get(string tpl) => Map().GetValueOrDefault(tpl);

    /// 是不是弹药盒那种「买了必须带货」的容器。
    public bool IsStackBox(string tpl) => Get(tpl)?.Stack.Count > 0;

    Dictionary<string, ItemDef> Load()
    {
        var d = new Dictionary<string, ItemDef>(StringComparer.OrdinalIgnoreCase);
        var properties = new Dictionary<string, JsonElement>(StringComparer.OrdinalIgnoreCase);
        var p = Path.Combine(_db, "templates", "items.json");
        using var doc = ReadOnlyJson.Read(p);
        foreach (var e in doc?.RootElement.ValueKind == JsonValueKind.Object ? doc.RootElement.EnumerateObject().ToArray() : [])
        {
            if (e.Value.ValueKind != JsonValueKind.Object) continue;
            var props = e.Value.TryGetProperty("_props", out var pr) ? pr : default;
            properties[e.Name] = props;
            // ⚠️ 槽位一共四个数组，别只读前两个：Slots 改装件、StackSlots 堆叠容器（弹药盒，只有它属于「买了必须带货」）、
            // Chambers 膛内那一发（slotId = patron_in_weapon，漏了它原版货架上了膛的枪会被判成子件塞错槽）、Cartridges 弹匣容量。
            // 占格：Width / Height 是裸物品的尺寸，武器还要加 ExtraSize*（装了配件往外撑出去几格），不加的话带枪管枪托的步枪画成 1 格。
            d[e.Name] = Definition(e.Name, ReadOnlyJson.Str(e.Value, "_name"), ReadOnlyJson.Str(e.Value, "_parent"), props);
        }
        var pending = ModItems.Scan(_eft).Where(m => !d.ContainsKey(m.Id)).ToList();
        while (pending.Count > 0)
        {
            var resolved = pending.Where(m => m.OwnTemplate || d.ContainsKey(m.CloneOf)).ToList();
            if (resolved.Count == 0) break;
            foreach (var m in resolved)
            {
                pending.Remove(m);
                if (d.ContainsKey(m.Id)) continue;
                var props = MergeProps(properties.GetValueOrDefault(m.CloneOf), m.Properties);
                properties[m.Id] = props;
                var parent = m.Parent.Length > 0 ? m.Parent : d.GetValueOrDefault(m.CloneOf)?.Parent ?? "";
                d[m.Id] = Definition(m.Id, m.En.Length > 0 ? m.En : m.Id, parent, props);
            }
        }
        return d;
    }

    static JsonElement MergeProps(JsonElement original, JsonElement? edited)
    {
        var values = original.ValueKind == JsonValueKind.Object ? original.EnumerateObject().ToDictionary(p => p.Name, p => p.Value) : new Dictionary<string, JsonElement>();
        if (edited is { ValueKind: JsonValueKind.Object } props)
            foreach (var prop in props.EnumerateObject()) values[prop.Name] = prop.Value;
        return JsonSerializer.SerializeToElement(values);
    }

    static ItemDef Definition(string id, string name, string parent, JsonElement props) => new(id, name, parent,
        Slots(props, "StackSlots"), [.. Slots(props, "Slots"), .. Slots(props, "Chambers"), .. Slots(props, "Cartridges")],
        Math.Max(1, Int(props, "Width") + Int(props, "ExtraSizeLeft") + Int(props, "ExtraSizeRight")),
        Math.Max(1, Int(props, "Height") + Int(props, "ExtraSizeUp") + Int(props, "ExtraSizeDown")));

    static List<SlotDef> Slots(JsonElement props, string key)
    {
        var list = new List<SlotDef>();
        if (props.ValueKind != JsonValueKind.Object) return list;
        if (!props.TryGetProperty(key, out var arr) || arr.ValueKind != JsonValueKind.Array) return list;
        foreach (var s in arr.EnumerateArray())
        {
            if (s.ValueKind != JsonValueKind.Object) continue;
            list.Add(new SlotDef(ReadOnlyJson.Str(s, "_name"), Bool(s, "_required"), Int(s, "_max_count"), Filter(s)));
        }
        return list;
    }

    /// 槽位允许装的 tpl（结构是 _props.filters[0].Filter[]）。
    static HashSet<string> Filter(JsonElement slot)
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (!slot.TryGetProperty("_props", out var p) || p.ValueKind != JsonValueKind.Object) return set;
        if (!p.TryGetProperty("filters", out var fs) || fs.ValueKind != JsonValueKind.Array) return set;
        foreach (var f in fs.EnumerateArray())
            if (f.ValueKind == JsonValueKind.Object && f.TryGetProperty("Filter", out var arr) &&
                arr.ValueKind == JsonValueKind.Array)
                foreach (var x in arr.EnumerateArray())
                    if (x.ValueKind == JsonValueKind.String) set.Add(x.GetString()!);
        return set;
    }

    static bool Bool(JsonElement e, string k) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.True;
    static int Int(JsonElement e, string k) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var i) ? i : 0;
}
