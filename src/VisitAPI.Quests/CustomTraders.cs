using System.Text.Json;
using System.Text.RegularExpressions;

namespace VisitAPI.Quests;

/// 一个可选的商人。Source 回答「这个商人到底存不存在」：spt = SPT 自带，一定在；mod = 某个 mod 的 db\traders\<id>\base.json，装了那个 mod 才在
/// （VisitAPI 不登记商人，内容包里的 traders\ 不算）；dlg = 只在 .dlg 文件头的 trader 行出现过（不代表它是个 SPT 商人）；used = 只在现有任务的 traderId 里出现过，来历不明。
public sealed record TraderOpt(string Id, string Zh, string En, string Source, string From);

/// SPT 自带商人之外的来源：自定义商人是别的 mod 加的、不在 SPT_Data 里，只列自带的话作者只能看到「未知商人 xxxxxxxx」。
/// ⚠️ .dlg 头部 trader 行里的 id 不一定是真的 SPT 商人（VisitAPI 不注册商人，只把对话挂到已有商人上），所以标出来源让界面提醒作者。
public static class CustomTraders
{
    public static List<TraderOpt> Scan(string eftRoot, string dlgDir, IEnumerable<string> usedIds,
                                       IReadOnlySet<string> sptIds)
    {
        var found = new Dictionary<string, TraderOpt>(StringComparer.OrdinalIgnoreCase);
        void Add(TraderOpt t)
        {
            if (t.Id.Length == 0 || sptIds.Contains(t.Id)) return;
            if (!found.ContainsKey(t.Id)) found[t.Id] = t;      // 先到先得：mod > dlg > used
        }

        foreach (var t in FromMods(eftRoot)) Add(t);
        foreach (var t in FromDlg(dlgDir)) Add(t);
        foreach (var id in usedIds) Add(new TraderOpt(id, "", "", "used", ""));
        return found.Values.OrderBy(x => x.Source == "mod" ? 0 : x.Source == "dlg" ? 1 : 2)
                           .ThenBy(x => x.En.Length > 0 ? x.En : x.Id, StringComparer.OrdinalIgnoreCase)
                           .ToList();
    }

    /// mod 自带的商人：user\mods\<mod>\db\traders\<id>\base.json（同 SPT_Data 的约定），外加 db\base.json 这种一个模组一位的写法。
    static IEnumerable<TraderOpt> FromMods(string eftRoot)
    {
        if (eftRoot.Length == 0) yield break;
        var mods = Path.Combine(eftRoot, "SPT_Runtime", "user", "mods");
        if (!Directory.Exists(mods)) yield break;
        foreach (var mod in Directory.GetDirectories(mods))
        {
            var dir = Path.Combine(mod, "db", "traders");
            var folders = Directory.Exists(dir) ? Directory.GetDirectories(dir).ToList() : [];
            if (File.Exists(Path.Combine(mod, "db", "base.json"))) folders.Add(Path.Combine(mod, "db"));
            foreach (var t in folders)
            {
                if (ReadBase(Path.Combine(t, "base.json")) is not { } b) continue;
                var id = b.Id ?? Path.GetFileName(t);              // 没写 _id：拿文件夹名
                if (!QuestValidator.IsMongoId(id)) continue;
                var name = b.Nick.Length > 0 ? b.Nick : Path.GetFileName(t);
                yield return new TraderOpt(id, name, name, "mod", Path.GetFileName(mod));
            }
        }
    }

    /// 商人 base.json 的 _id 和 nickname：没写 / 写成 null 的 _id 回 null（调用方填默认值）；读不动或这两项不是字符串 → 整个回 null，这位商人跳过。
    static (string? Id, string Nick)? ReadBase(string path)
    {
        try
        {
            using var doc = JsonDocument.Parse(JsonBytes.Read(path));
            var id = doc.RootElement.TryGetProperty("_id", out var i) ? i.GetString() : null;
            var nick = doc.RootElement.TryGetProperty("nickname", out var n) ? n.GetString() ?? "" : "";
            return (id, nick);
        }
        catch { return null; }
    }

    /// .dlg 头部的 trader 名字 id（读法同编译器）：只是对话里的说话人，未必是注册过的商人。
    static IEnumerable<TraderOpt> FromDlg(string dlgDir)
    {
        if (dlgDir.Length == 0 || !Directory.Exists(dlgDir)) yield break;
        foreach (var f in Directory.GetFiles(dlgDir, "*.dlg"))
        {
            (string Id, string Name)? t = null;
            try { t = VisitAPI.Script.ScriptFiles.Trader(f); }
            catch { }
            if (t is not { } x) continue;
            yield return new TraderOpt(x.Id, x.Name, x.Name, "dlg", Path.GetFileName(f));
        }
    }
}
