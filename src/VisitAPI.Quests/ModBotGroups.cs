using System.Text.Json;

namespace VisitAPI.Quests;

/// 一个击杀目标组：Roles 整组写进 Kills 条件的 savageRole；Boss 只管界面上的小标。
public sealed record BotGroup(string Name, bool Boss, string[] Roles);

/// 模组 BOT 的击杀目标组：给 BlackDivision（Lead / Assault / Breacher / Support / Ib 一组，像 Raider）和 Wedge（BOSS）两个选项，不逐个列角色。
/// 角色是 BlackDivision 借 MoreBotsAPI 在代码里注册的、数据文件里只看得到一半，名字照它启动日志「Successfully added <角色> : <编号>」那 6 行写死。
/// ⚠️ 只有本机装了 BlackDivision（认它的 db\bots\sharedTypes\blackDiv.json）才下发，没装的写进任务客户端认不出。离线扫，不连服务端（同 ModItems）。
public static class ModBotGroups
{
    static readonly BotGroup[] BlackDivision =
    [
        new("BlackDivision", false, ["blackDivLead", "blackDivAssault", "blackDivBreacher", "blackDivSupport", "blackDivIb"]),
        new("Wedge", true, ["bossWedge"]),
    ];

    /// 原版兵种编号 0～85（EFT 1.3），模组登记的自定义兵种比它大
    const int NativeMax = 85;

    public static BotGroup[] Scan(string eftRoot)
    {
        if (eftRoot.Length == 0) return [];
        var mods = Path.Combine(eftRoot, "SPT_Runtime", "user", "mods");
        if (!Directory.Exists(mods)) return [];
        return Directory.GetDirectories(mods).Any(m => File.Exists(Path.Combine(m, "db", "bots", "sharedTypes", "blackDiv.json")))
            ? BlackDivision : [];
    }

    /// 模组自己登记的自定义兵种：模组的 db\bots\*.json 一份一个兵种，role 写数字编号（比原版 0～85 大）、name 写游戏里显示的全名；
    /// 每个兵种一组、算 BOSS（击杀目标多一个按全名的选项，savageRole 写 ["<编号>"]）。对不上这个格式、没装、读不动的跳过；只给任务页用（BOT 服装页是 WTT 的外观文件）。
    public static BotGroup[] Custom(string eftRoot)
    {
        if (eftRoot.Length == 0) return [];
        var mods = Path.Combine(eftRoot, "SPT_Runtime", "user", "mods");
        if (!Directory.Exists(mods)) return [];
        var list = new List<BotGroup>();
        foreach (var mod in Directory.GetDirectories(mods).Order(StringComparer.OrdinalIgnoreCase))
        {
            var dir = Path.Combine(mod, "db", "bots");
            if (!Directory.Exists(dir)) continue;
            foreach (var file in Directory.GetFiles(dir, "*.json").Order(StringComparer.OrdinalIgnoreCase))
                if (ReadCustom(file) is { } g && !list.Any(x => x.Roles[0] == g.Roles[0])) list.Add(g);
        }
        return list.ToArray();
    }

    static BotGroup? ReadCustom(string file)
    {
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(file),
                new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
            var r = doc.RootElement;
            if (r.ValueKind != JsonValueKind.Object) return null;
            var role = Str(r, "role")?.Trim();
            var name = Str(r, "name")?.Trim();
            if (string.IsNullOrEmpty(role) || string.IsNullOrEmpty(name)) return null;
            return int.TryParse(role, out var n) && n > NativeMax && role == n.ToString() ? new BotGroup(name, true, [role]) : null;
        }
        catch { return null; }   // 读不动 / 不是 JSON：跳过，和没装一样
    }

    static string? Str(JsonElement o, string key) =>
        o.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
}
