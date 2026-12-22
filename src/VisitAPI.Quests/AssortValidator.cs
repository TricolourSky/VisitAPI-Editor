using System.Text.Json.Nodes;

namespace VisitAPI.Quests;

/// 货架校验，拦「服务端不报错、进游戏才发现」的三类坑：容器只写了壳（弹药盒没写弹，买到 0/20 的空盒）；
/// 三张表对不齐（在 items 里、价格或忠诚等级没跟上 = 看得见买不了）；子件塞错槽（slotId 不是模板槽位名或 tpl 不在白名单 = 静默失效）。
/// 只回码和参数，人话在界面的中英表里。
public static class AssortValidator
{
    public static List<Issue> Run(AssortStore store, ItemIndex items)
    {
        var res = new List<Issue>();
        // 拿不到物品表就别装懂：不然每个 tpl 都被判成「不存在」，全是假警报
        if (!items.Ok) res.Add(new Issue("warn", "", "as_no_itemdb", []));
        foreach (var a in store.All()) CheckScheme(a, items, res);
        foreach (var (file, why) in store.Broken) res.Add(new Issue("err", file, "broken_file", [file, why]));
        return res;
    }

    /// 一份清单（一个商人的货架）：每件根商品的价格 / 忠诚等级 / 物品本身，再查两种孤儿。
    static void CheckScheme(AssortRef a, ItemIndex items, List<Issue> res)
    {
        var where = a.File + (a.Kind == "wtt" ? "#" + a.TraderKey : "");
        void Err(string code, params string[] x) => res.Add(new Issue("err", where, code, x));
        void Warn(string code, params string[] x) => res.Add(new Issue("warn", where, code, x));

        var barter = a.Scheme["barter_scheme"] as JsonObject ?? [];
        var loyal = a.Scheme["loyal_level_items"] as JsonObject ?? [];
        var roots = AssortStore.Roots(a.Scheme);

        if (a.Kind == "single" && a.TraderKey.Length == 0) Warn("as_no_trader");
        if (roots.Count == 0) { Warn("as_empty"); return; }

        // 整份清单只摊一次、子件按 parentId 分好组（每件根商品各筛一遍是 根商品数 × 物品数，原版货架 2331 件时很明显）
        var entries = AssortStore.Items(a.Scheme);
        var kids = entries.ToLookup(i => ReadOnlyJson.Str(i, "parentId"));
        foreach (var r in roots)
        {
            var id = ReadOnlyJson.Str(r, "_id");
            var tpl = ReadOnlyJson.Str(r, "_tpl");
            if (barter[id] == null) Err("as_no_price", id, tpl);
            else if (!PriceOk(barter[id])) Err("as_price_bad", id, tpl);
            if (loyal[id] == null) Err("as_no_loyalty", id, tpl);
            if (items.Ok) CheckItem(id, tpl, kids[id], items, Err, Warn);
        }
        Orphans(roots, entries, barter, loyal, Warn);
    }

    /// 两种孤儿，都只报 warn。
    static void Orphans(List<JsonObject> roots, List<JsonObject> entries, JsonObject barter, JsonObject loyal, Action<string, string[]> warn)
    {
        // 价格表 / 等级表指向货架上没有的 id（多半是删商品时漏删）。
        // ⚠️ 只报 warn：SPT 直接忽略这种残留，原版 6 个商人 2331 件商品里就带着 15 条，报 err 一导入原版就一片红。
        var rootIds = roots.Select(x => ReadOnlyJson.Str(x, "_id")).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var k in barter.Select(x => x.Key).Concat(loyal.Select(x => x.Key)).Distinct())
            if (!rootIds.Contains(k)) warn("as_orphan", [k]);

        // items 里的孤儿：parentId 指着已经不在这份清单里的 id（删商品只删了一层子件时留下的孙辈；服务端不报错，游戏里那件是残的）。
        var allIds = entries.Select(x => ReadOnlyJson.Str(x, "_id")).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var it in entries)
        {
            var pid = ReadOnlyJson.Str(it, "parentId");
            if (pid.Length > 0 && pid != "hideout" && !allIds.Contains(pid))
                warn("as_orphan_item", [ReadOnlyJson.Str(it, "_id"), pid]);
        }
    }

    /// 单件商品：tpl 认不认识、是不是空容器、子件（kids = parentId 指着它的那些）塞得对不对。
    static void CheckItem(string id, string tpl, IEnumerable<JsonObject> kids, ItemIndex items,
        Action<string, string[]> err, Action<string, string[]> warn)
    {
        var def = items.Get(tpl);
        if (def == null) { err("as_bad_tpl", [id, tpl]); return; }

        // ① 堆叠容器（弹药盒）：不写内容就是空盒
        foreach (var s in def.Stack)
        {
            var inSlot = kids.Where(k => ReadOnlyJson.Str(k, "slotId") == s.Name).ToList();
            if (inSlot.Count == 0) { warn("as_empty_container", [id, tpl, s.Name, s.Max.ToString()]); continue; }
            foreach (var k in inSlot)
            {
                var ktpl = ReadOnlyJson.Str(k, "_tpl");
                if (s.Filter.Count > 0 && !s.Filter.Contains(ktpl)) err("as_bad_child_tpl", [id, ktpl, s.Name]);
                var n = Count(k);
                if (s.Max > 0 && n > s.Max) err("as_over_capacity", [id, n.ToString(), s.Max.ToString()]);
            }
        }
        // ② 子件的槽位名必须是模板里真有的槽
        var names = def.Stack.Select(x => x.Name).Concat(def.Mods.Select(x => x.Name))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var k in kids)
        {
            var slot = ReadOnlyJson.Str(k, "slotId");
            if (slot.Length > 0 && !names.Contains(slot)) err("as_bad_child_slot", [id, slot, tpl]);
        }
    }

    static int Count(JsonObject item) =>
        (item["upd"] as JsonObject)?["StackObjectsCount"] is JsonValue v && v.TryGetValue<int>(out var n) ? n : 1;

    /// 价格条目站不站得住：外层是几种付法（或）、内层是要一起给的东西（且），叶子必须写 _tpl（货币或换物要的那件）。
    /// ⚠️ 缺 _tpl 服务端照样启动（MongoId 成空串），玩家在货架上点这件时客户端当场抛「找不到模板」；空价格表同理（客户端硬取 [0][0]）。
    static bool PriceOk(JsonNode? n)
    {
        var offers = (n as JsonArray)?.OfType<JsonArray>().ToList() ?? [];
        if (offers.Count == 0 || offers[0].Count == 0) return false;
        return offers.SelectMany(o => o.OfType<JsonObject>())
                     .All(x => ReadOnlyJson.Str(x, "_tpl").Length > 0);
    }

    /// 落盘前的最后一道闸：第一个不能当 MongoId 用的 id（没有回 null）；only = 只查这几份（相对名，空 = 全查；存盘时只查这次要写的，别让没动过的旧文件卡死保存）。
    /// ⚠️ SPT 把 barter_scheme / loyal_level_items 的键、items 的 _id / _tpl、价格里的 _tpl 都反序列化成 MongoId，一个不合法服务端就启动不了，
    /// 所以这条不走 Issue（提示、文件照存）而是让保存直接失败。24 位判法用 QuestValidator.IsMongoId（全项目一份；自己写 ^…{24}$ 会放过结尾带换行的 id）。
    public static (string File, string Id)? FatalId(AssortStore store, ICollection<string>? only = null)
    {
        var pick = only == null ? null : new HashSet<string>(only, StringComparer.OrdinalIgnoreCase);
        foreach (var (name, root) in store.Files)
        {
            if (pick != null && !pick.Contains(name)) continue;
            // ⚠️ 根对象和它的每个对象子节点都查，别走 store.All()：认不出的文件形状（单商人写法丢进 CustomAssortSchemes\）
            // 会被摊成一堆没有 barter_scheme 的「伪商人」，整份一条没查就放行（闸门要失败关闭）。
            foreach (var o in new[] { root }.Concat(root.Select(kv => kv.Value).OfType<JsonObject>()))
            {
                var bad = BadIdIn(o);
                if (bad != null) return (name, bad);
            }
        }
        return null;
    }

    /// 一份清单里第一个不能当 MongoId 用的 id；缺字段时回字段名（人话在界面的中英表里）。
    static string? BadIdIn(JsonObject scheme)
    {
        foreach (var t in new[] { "barter_scheme", "loyal_level_items" })
            foreach (var kv in scheme[t] as JsonObject ?? [])
                if (!QuestValidator.IsMongoId(kv.Key)) return kv.Key;
        foreach (var it in AssortStore.Items(scheme))
            foreach (var f in new[] { "_id", "_tpl" })
            {
                var v = ReadOnlyJson.Str(it, f);
                if (!QuestValidator.IsMongoId(v)) return v.Length == 0 ? f : v;
            }
        // 价格里的 _tpl 同样是 MongoId；空串放过（MongoId 认空串，缺 _tpl 是 PriceOk 管的进游戏才炸那类，不该卡住保存）
        foreach (var kv in scheme["barter_scheme"] as JsonObject ?? [])
            foreach (var or in kv.Value as JsonArray ?? [])
                foreach (var leaf in or as JsonArray ?? [])
                {
                    var v = ReadOnlyJson.Str(leaf as JsonObject, "_tpl");
                    if (v.Length > 0 && !QuestValidator.IsMongoId(v)) return v;
                }
        return null;
    }
}
