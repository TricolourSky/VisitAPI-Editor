using System.Text.Json;
using VisitAPI.Packs;

namespace VisitAPI.Quests;

/// 一件模组加的物品：Mod 是来源目录名，CloneOf 是它克隆的原版 tpl（货架校验拿那件的槽位当自己的）；
/// OwnTemplate = 自带完整模板、不靠克隆（内容包的物品，Properties 就是它的 _props）。
public sealed record ModItem(string Id, string Cat, string Zh, string En, int Price, string Mod, string CloneOf,
    JsonElement? Properties = null, string Parent = "", bool OwnTemplate = false);

/// 离线扫模组注册的物品（不连运行中的 SPT 服务端）。只认 WTT-ServerCommonLib 的约定：user\mods\<mod>\db\CustomItems\**\*.json（CustomQuestItems 同形），
/// 每个文件 { "<新 tpl>": { itemTplToClone, handbookParentId, handbookPriceRoubles, locales.en.name, … } }；中英名先取该模组 db\CustomLocales\{ch,en}.json 的「<id> Name」，没有再退回配置里的 locales。
/// ⚠️ 用代码注册物品的模组扫不到（扫不到 ≠ 不存在，界面措辞停在「没找到」）；坏文件、键不是 24 位 hex 的条目跳过，别让一个模组拖垮整表。
public static class ModItems
{
    static readonly JsonDocumentOptions Lenient = new() { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip };
    static (string Key, List<ModItem> Items)? _cache;
    static readonly EnumerationOptions Recursive = new() { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint };

    public static string Revision(string eftRoot)
    {
        var mods = Path.Combine(eftRoot, "SPT_Runtime", "user", "mods");
        if (eftRoot.Length == 0 || !Directory.Exists(mods)) return eftRoot;
        var paths = Directory.GetDirectories(mods).SelectMany(mod =>
            new[] { "CustomItems", "CustomQuestItems", "CustomLocales" }.Select(d => Path.Combine(mod, "db", d))
                .Concat(PackItemDirs(mod))
                .Where(Directory.Exists).SelectMany(d => Directory.GetFiles(d, "*.json", Recursive))
                .Append(Path.Combine(mod, "VisitAPI-Server.dll")));
        return ReadOnlyJson.Revision(paths);
    }

    /// 内容包的 <模组>\packs\*\items 也算进变更指纹。
    static IEnumerable<string> PackItemDirs(string mod)
    {
        var packs = Path.Combine(mod, PackLayout.PacksDir);
        return Directory.Exists(packs) ? Directory.GetDirectories(packs).Select(p => Path.Combine(p, "items")) : [];
    }

    public static List<ModItem> Scan(string eftRoot)
    {
        var list = new List<ModItem>();
        var revision = Revision(eftRoot);
        if (_cache is { } cached && cached.Key == revision) return cached.Items;
        if (eftRoot.Length == 0) return list;
        var mods = Path.Combine(eftRoot, "SPT_Runtime", "user", "mods");
        if (!Directory.Exists(mods)) return list;
        foreach (var mod in Directory.GetDirectories(mods))
        {
            var dirs = new[] { "CustomItems", "CustomQuestItems" }.Select(d => Path.Combine(mod, "db", d)).Where(Directory.Exists).ToList();
            if (QuestImages.RegistersMod(mod)) list.AddRange(VisitApiItems(mod));
            if (dirs.Count == 0) continue;
            var locs = Path.Combine(mod, "db", "CustomLocales");   // 「<id> Name」→ 名字；模组手写的文件，允许注释和尾逗号
            var zh = ReadOnlyJson.Locale(Path.Combine(locs, "ch.json"), lenient: true);
            var en = ReadOnlyJson.Locale(Path.Combine(locs, "en.json"), lenient: true);
            var name = Path.GetFileName(mod);
            foreach (var f in dirs.SelectMany(d => Directory.GetFiles(d, "*.json", Recursive)))
            {
                JsonDocument doc;
                try { doc = JsonDocument.Parse(JsonBytes.Read(f), Lenient); } catch { continue; }
                using var _ = doc;
                if (doc.RootElement.ValueKind != JsonValueKind.Object) continue;
                foreach (var e in doc.RootElement.EnumerateObject())
                {
                    if (!QuestValidator.IsMongoId(e.Name) || e.Value.ValueKind != JsonValueKind.Object) continue;
                    var v = e.Value;
                    list.Add(new ModItem(e.Name, ReadOnlyJson.Str(v, "handbookParentId"),
                        zh.GetValueOrDefault(e.Name + " Name") is { Length: > 0 } z ? z : LocName(v, "ch"),
                        en.GetValueOrDefault(e.Name + " Name") is { Length: > 0 } n ? n : LocName(v, "en"),
                        // ⚠️ 先认类型：价格不是数字（null / "15000"）时 TryGetInt32 直接抛，整张物品表和货架页跟着 500；不是数字按 0
                        v.TryGetProperty("handbookPriceRoubles", out var p) && p.ValueKind == JsonValueKind.Number && p.TryGetInt32(out var pr) ? pr : 0,
                        name, ReadOnlyJson.Str(v, "itemTplToClone"),
                        v.TryGetProperty("overrideProperties", out var props) && props.ValueKind == JsonValueKind.Object ? props.Clone() : null,
                        ReadOnlyJson.Str(v, "parentId")));
                }
            }
        }
        _cache = (revision, list);
        return list;
    }

    /// VisitAPI 自己的物品：每个内容包的 items\*.json，列表上标「模组/包」。
    static IEnumerable<ModItem> VisitApiItems(string mod)
    {
        foreach (var pack in PackLayout.Discover(mod))
        {
            var label = Path.GetFileName(mod) + "/" + pack.Name;
            foreach (var file in PackLayout.DataFiles(pack, "items"))
            {
                JsonDocument doc;
                try { doc = JsonDocument.Parse(JsonBytes.Read(file), Lenient); } catch { continue; }
                using (doc)
                {
                    if (doc.RootElement.ValueKind != JsonValueKind.Object) continue;
                    foreach (var entry in doc.RootElement.EnumerateObject())
                    {
                        var value = entry.Value;
                        if (!QuestValidator.IsMongoId(entry.Name) || value.ValueKind != JsonValueKind.Object ||
                            !value.TryGetProperty("template", out var tpl) || tpl.ValueKind != JsonValueKind.Object) continue;
                        var hb = value.TryGetProperty("handbook", out var h) && h.ValueKind == JsonValueKind.Object ? h : default;
                        var price = hb.ValueKind == JsonValueKind.Object && hb.TryGetProperty("price", out var p) && p.ValueKind == JsonValueKind.Number && p.TryGetDouble(out var amount)
                            ? (int)Math.Clamp(amount, 0, int.MaxValue) : 0;
                        string Name(string lang) => value.TryGetProperty("locales", out var ls) && ls.ValueKind == JsonValueKind.Object
                            && ls.TryGetProperty(lang, out var l) && l.ValueKind == JsonValueKind.Object ? ReadOnlyJson.Str(l, "Name") : "";
                        yield return new(entry.Name, ReadOnlyJson.Str(hb, "parentId"), Name("ch"), Name("en"), price, label, "",
                            tpl.TryGetProperty("_props", out var props) && props.ValueKind == JsonValueKind.Object ? props.Clone() : null,
                            ReadOnlyJson.Str(tpl, "_parent"), OwnTemplate: true);
                    }
                }
            }
        }
    }

    /// 配置里的 locales.<lang>.name；要的语言没有就退回 en。
    static string LocName(JsonElement v, string lang)
    {
        if (!v.TryGetProperty("locales", out var l) || l.ValueKind != JsonValueKind.Object) return "";
        foreach (var k in new[] { lang, "en" })
            if (l.TryGetProperty(k, out var x) && ReadOnlyJson.Str(x, "name") is { Length: > 0 } n) return n;
        return "";
    }
}
