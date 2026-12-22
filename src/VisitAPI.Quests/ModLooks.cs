using System.Text.Json;

namespace VisitAPI.Quests;

/// 一个「内容库」候选：某个模组的 db 目录里有多少 BOT / 货架 / 外观内容。
public sealed record ModRoot(string Path, string Mod, int Bots, int Assorts, bool Looks);

/// 扫这个模组自己注册的外观（WTT-CommonLib 的三个配置目录）：模组加的外观没有统一注册表，只以配置文件躺在模组 db 里、等 WTT 启动时灌进游戏，
/// BOT 外观校验要认出作者自己的衣服只能照 WTT 的约定读（这里只要 id 和分区；界面上能挑的那份连名字一起读，见 ModWear）。
public static class ModLooks
{
    /// 扫出所有放着 BOT 外观或商人货架的模组 db 目录：按 WTT-CommonLib 定的标志目录认（CustomBotLoadouts / assort.json / CustomClothing…），
    /// 不按模组名认，照它写的模组（包括作者自己新建的）都认得出；WTT-ServerCommonLib 自己的 db 只有 CustomLocales、不带标志，不会列成候选。
    public static List<ModRoot> ScanRoots(string eftRoot)
    {
        var found = new List<ModRoot>();
        if (eftRoot.Length == 0) return found;
        var mods = System.IO.Path.Combine(eftRoot, "SPT_Runtime", "user", "mods");
        if (!Directory.Exists(mods)) return found;
        foreach (var m in Directory.GetDirectories(mods).OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
        {
            var db = System.IO.Path.Combine(m, "db");
            if (!Directory.Exists(db)) continue;
            var r = Describe(db, System.IO.Path.GetFileName(m));
            if (r.Bots == 0 && r.Assorts == 0 && !r.Looks) continue;
            found.Add(r);
        }
        // 内容多的排前面：作者八成想编的就是那个
        return found.OrderByDescending(x => x.Bots + x.Assorts).ToList();
    }

    /// 一个模组 db 目录里几份 BOT 外观、几份货架、带没带服装 / 头 / 语音（候选列表和换库卡的「当前」同一个口径）；mod = 界面上叫它什么。
    public static ModRoot Describe(string db, string mod)
    {
        var bots = Count(System.IO.Path.Combine(db, "CustomBotLoadouts"));
        var assorts = (File.Exists(System.IO.Path.Combine(db, "assort.json")) ? 1 : 0)
                    + Count(System.IO.Path.Combine(db, AssortStore.WttDir));
        var looks = new[] { "CustomClothing", "CustomHeads", "CustomVoices" }
            .Any(d => Directory.Exists(System.IO.Path.Combine(db, d)));
        return new ModRoot(db, mod, bots, assorts, looks);
    }

    /// 目录里几份 json（不读内容，读坏的也算一份）。
    static int Count(string dir) => Directory.Exists(dir) ? Directory.GetFiles(dir, "*.json").Length : 0;

    public static List<LookRow> Scan(string modDbDir)
    {
        var list = new List<LookRow>();
        if (modDbDir.Length == 0) return list;
        Clothing(Path.Combine(modDbDir, "CustomClothing"), list);
        Simple(Path.Combine(modDbDir, "CustomHeads"), "head", list);
        Simple(Path.Combine(modDbDir, "CustomVoices"), "voice", list);
        return list;
    }

    /// 服装文件是数组，一条里可能同时带上装（top）、手（hands）、下装（bottom）。
    static void Clothing(string dir, List<LookRow> list)
    {
        foreach (var e in Roots(dir))
        {
            if (e.ValueKind != JsonValueKind.Array) continue;
            foreach (var c in e.EnumerateArray())
            {
                if (c.ValueKind != JsonValueKind.Object) continue;
                Add(list, ReadOnlyJson.Str(c, "topId"), "body");
                Add(list, ReadOnlyJson.Str(c, "handsId"), "hands");
                Add(list, ReadOnlyJson.Str(c, "bottomId"), "feet");
            }
        }
    }

    /// 头和语音的文件是字典：{"<id>": {…}}。
    static void Simple(string dir, string slot, List<LookRow> list)
    {
        foreach (var e in Roots(dir))
        {
            if (e.ValueKind != JsonValueKind.Object) continue;
            foreach (var p in e.EnumerateObject())
                if (p.Value.ValueKind == JsonValueKind.Object) Add(list, p.Name, slot);
        }
    }

    static void Add(List<LookRow> list, string id, string slot)
    {
        if (id.Length > 0) list.Add(new LookRow(id, slot, "mod"));
    }

    /// 目录里每个 json 的根元素；坏文件跳过（外观目录读不动不该让整个模块打不开）。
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
