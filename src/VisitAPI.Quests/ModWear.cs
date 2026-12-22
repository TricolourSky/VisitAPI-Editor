using System.Text.Json;

namespace VisitAPI.Quests;

/// 作者自己做的一件「可穿的东西」；Parts 是它填 bot appearance 的哪几个槽：上装 {body, hands}（同一条记录里的两个 id）｜下装 {feet}｜头 {head}。
public sealed record WearRow(string Key, string Kind, string Zh, string En,
                             Dictionary<string, string> Parts);

/// 扫这个模组自己注册的可穿戴内容，保留 WTT 的分组：CustomClothing\*.json 是数组，每条带 type（top → topId + handsId，bottom → bottomId）；
/// CustomHeads\*.json、CustomVoices\*.json 是字典 id → { locales: {en,ch}, … }（语音的槽和别的部位同形，也是 id → 权重）。
/// ⚠️ 「上装和手出自同一条记录」必须留住（ModLooks 把它们拍平了）：界面靠它告诉作者「换了上装不换手，NPC 会露出中空的手臂」。
public static class ModWear
{
    public static List<WearRow> Scan(string modDbDir)
    {
        var list = new List<WearRow>();
        if (modDbDir.Length == 0) return list;
        Clothing(Path.Combine(modDbDir, "CustomClothing"), list);
        // 头和语音的配置文件同形（id → {locales:{en,ch}, …} 的字典），只差放哪个槽，共用一个读法
        Simple(Path.Combine(modDbDir, "CustomHeads"), "head", list);
        Simple(Path.Combine(modDbDir, "CustomVoices"), "voice", list);
        return list;
    }

    static void Clothing(string dir, List<WearRow> list)
    {
        foreach (var root in Roots(dir))
        {
            if (root.ValueKind != JsonValueKind.Array) continue;
            foreach (var e in root.EnumerateArray())
            {
                if (e.ValueKind != JsonValueKind.Object) continue;
                var parts = new Dictionary<string, string>(StringComparer.Ordinal);
                Put(parts, "body", ReadOnlyJson.Str(e, "topId"));
                Put(parts, "hands", ReadOnlyJson.Str(e, "handsId"));
                Put(parts, "feet", ReadOnlyJson.Str(e, "bottomId"));
                if (parts.Count == 0) continue;              // 一个 id 都没有的条目，跳过
                var (zh, en) = Loc(e, obj: true);
                // key 用 suiteId（同一条记录的 top / hands 共用一个 key，界面才认得出是一套）；没有 suiteId 退回第一个部位 id
                var key = ReadOnlyJson.Str(e, "suiteId");
                if (key.Length == 0) key = parts.Values.First();
                list.Add(new WearRow(key, ReadOnlyJson.Str(e, "type") == "bottom" ? "bottom" : "top", zh, en, parts));
            }
        }
    }

    /// 头 / 语音：文件是字典 id → {locales:{en,ch}, …}，一条只填一个槽。
    static void Simple(string dir, string slot, List<WearRow> list)
    {
        foreach (var root in Roots(dir))
        {
            if (root.ValueKind != JsonValueKind.Object) continue;
            foreach (var p in root.EnumerateObject())
            {
                if (p.Value.ValueKind != JsonValueKind.Object) continue;
                var (zh, en) = Loc(p.Value, obj: false);
                var fb = ReadOnlyJson.Str(p.Value, "name");  // 没写 locales 时拿 name 兜底
                list.Add(new WearRow(p.Name, slot,
                    zh.Length > 0 ? zh : fb.Length > 0 ? fb : p.Name,
                    en.Length > 0 ? en : fb.Length > 0 ? fb : p.Name,
                    new Dictionary<string, string>(StringComparer.Ordinal) { [slot] = p.Name }));
            }
        }
    }

    static void Put(Dictionary<string, string> d, string slot, string id)
    { if (id.Length > 0) d[slot] = id; }

    /// 中英名；obj = true 是服装那种 {"ch":{"name":…}}，false 是头那种 {"ch":"…"}
    static (string Zh, string En) Loc(JsonElement e, bool obj)
    {
        if (!e.TryGetProperty("locales", out var l) || l.ValueKind != JsonValueKind.Object) return ("", "");
        return (Pick(l, "ch", obj), Pick(l, "en", obj));
    }

    static string Pick(JsonElement locales, string lang, bool obj)
    {
        if (!locales.TryGetProperty(lang, out var v)) return "";
        if (!obj) return v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";
        return v.ValueKind == JsonValueKind.Object ? ReadOnlyJson.Str(v, "name") : "";
    }

    /// 目录里每个 json 的根元素；坏文件跳过（一个读不动不该让整个模块打不开）。
    static IEnumerable<JsonElement> Roots(string dir)
    {
        if (!Directory.Exists(dir)) yield break;
        foreach (var f in Directory.GetFiles(dir, "*.json").OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
        {
            JsonDocument? doc = null;
            try { doc = JsonDocument.Parse(JsonBytes.Read(f)); } catch { }
            if (doc == null) continue;
            using (doc) yield return doc.RootElement.Clone();
        }
    }
}
