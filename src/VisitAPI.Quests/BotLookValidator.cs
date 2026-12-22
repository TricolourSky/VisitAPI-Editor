using System.Text.Json.Nodes;

namespace VisitAPI.Quests;

/// bot 外观的校验：拦「服务端不报错、进游戏才发现没生效」的坑；只回码和参数，人话在界面的中英表里。
public static class BotLookValidator
{
    public static List<Issue> Run(BotLookStore looks, Customization cat, IReadOnlyList<string> botTypes)
    {
        var known = botTypes.ToHashSet(StringComparer.Ordinal);        // 全小写，故意区分大小写
        var slotOf = cat.SlotById();
        var res = new List<Issue>();

        // ⚠️ 没有 SPT 数据时不能照常校验：bot 类型表和原生外观表都来自 SPT_Data，找不到游戏目录时都是空的，
        // 照常跑每个文件都成「不认识的 bot 类型」、每个原生 id 都成「不存在」（全是假警报），所以只说一句「没法校验」。
        var canCheckTypes = known.Count > 0;
        var canCheckIds = cat.HasSpt;
        if (!canCheckTypes || !canCheckIds) res.Add(new Issue("warn", "", "bot_no_sptdata", []));

        foreach (var (file, obj) in looks.Files.OrderBy(x => x.Key, StringComparer.OrdinalIgnoreCase))
        {
            var type = BotLookStore.TypeOf(file);
            if (canCheckTypes) CheckName(res, file, type, known);

            var total = 0;
            foreach (var slot in Customization.Slots)
                foreach (var (id, weight) in BotLookStore.Slot(obj, slot))
                {
                    total++;
                    if (canCheckIds)
                    {
                        if (!slotOf.TryGetValue(id, out var real)) res.Add(Err(file, "bot_unknown_id", id, slot));
                        else if (real != slot) res.Add(Err(file, "bot_wrong_slot", id, slot, real));
                    }
                    // 权重不依赖任何外部数据，什么时候都能查
                    if (weight <= 0) res.Add(Err(file, "bot_bad_weight", id, weight.ToString()));
                }
            // 一个条目都没有的文件游戏不报错，但肯定不是作者想要的
            if (total == 0 && !(obj["inventory"] is JsonObject inventory && inventory.Count > 0)) res.Add(new Issue("warn", file, "bot_empty", [type]));
        }

        foreach (var (file, why) in looks.Broken) res.Add(Err(file, "broken_file", file, why));
        return res;
    }

    /// 文件名必须逐字符等于某个真实 bot 类型；大小写不对单独报一条（最容易犯也最容易改：bossKilla.json → bosskilla.json）。
    static void CheckName(List<Issue> res, string file, string type, HashSet<string> known)
    {
        if (known.Contains(type)) return;
        if (known.Contains(type.ToLowerInvariant())) res.Add(Err(file, "bot_case", type, type.ToLowerInvariant()));
        else res.Add(new Issue("warn", file, "bot_unknown_type", [type]));
    }

    static Issue Err(string file, string code, params string[] args) => new("err", file, code, args);
}
