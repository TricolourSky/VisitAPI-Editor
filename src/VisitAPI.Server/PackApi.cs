using VisitAPI.Packs;
using VisitAPI.Quests;

namespace VisitAPI.Server;

/// 顶栏「内容包」牌子和它的下拉卡（换包入口）：这台机器上 VisitAPI-Server 的 packs\ 里有哪些包、
/// 各几条任务几份剧本，和「＋ 新建内容包」。点一个包换过去走现成的 POST /api/quests/root；新建走 Workspace.SetQuestDb（建 pack.json 和文件夹，顺手换过去）。
public static class PackApi
{
    /// 新包名字里不许有的字：Windows 文件名的禁字。
    static readonly char[] Forbidden = ['\\', '/', ':', '*', '?', '"', '<', '>', '|'];

    /// 新建内容包的请求体：只带名字（文件夹名）。
    public sealed record NewReq(string? Name);

    /// 挂两条：列包（带计数）、新建一个包。
    public static void Map(WebApplication app, Workspace ws)
    {
        app.MapGet("/api/packs", () => Results.Json(List(ws)));
        app.MapPost("/api/packs/new", (NewReq r) => New(ws, r));
    }

    /// GET /api/packs：packs\ 在哪（dir，没找到 VisitAPI-Server 是空串）、现在用的是哪个（cur；pack = 它在不在某个 packs\ 下面，
    /// name = 牌子上写的名字：包写文件夹名，老布局写模组名），每个包一行（名字、路径、几条任务、几份剧本、几份读不动）。
    /// 现在用的不在这个 packs\ 里（老布局 db、别的模组下的包）也列出来，排第一、标 other。
    static object List(Workspace ws)
    {
        var dir = PacksDir(ws);
        var cur = ws.HasQuestDb ? Path.TrimEndingDirectorySeparator(ws.QuestDb) : "";
        var rows = new List<object>();
        var listed = Directory.Exists(dir)
            ? Directory.GetDirectories(dir).OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList() : [];
        var inList = listed.Any(p => p.Equals(cur, StringComparison.OrdinalIgnoreCase));
        if (cur.Length > 0 && !inList) rows.Add(Row(cur, QuestImages.IsPack(cur) ? QuestImages.ModName(cur) : LibName(cur), true, true));
        foreach (var p in listed.OrderByDescending(p => p.Equals(cur, StringComparison.OrdinalIgnoreCase)))
            rows.Add(Row(p, Path.GetFileName(p), p.Equals(cur, StringComparison.OrdinalIgnoreCase), false));
        return new { eft = ws.EftRoot, dir, cur, pack = cur.Length > 0 && QuestImages.IsPack(cur), name = cur.Length > 0 ? LibName(cur) : "", packs = rows };
    }

    /// 下拉卡的一行：名字、路径、计数（Count），是不是现在用的、是不是 packs\ 外面的。
    static object Row(string path, string name, bool cur, bool other)
    {
        var (quests, scripts, bad) = Count(path);
        return new { name, path, quests, scripts, bad, cur, other };
    }

    /// 一个包的计数，口径同任务页和保存即编译：任务 = quests\*.json 顶层的任务（QuestStore 读，编出来的启动器不算），
    /// 剧本 = scripts\ 里文件名是 24 位 id 的 .dlg（DlgLinks.Files）。读不动的任务文件只记进 bad，不让整张单子 500；整个文件夹读不动也只记一份 bad。
    static (int Quests, int Scripts, int Bad) Count(string pack)
    {
        try
        {
            var store = new QuestStore(pack);
            store.Load();
            return (store.All().Count(), DlgLinks.Files(Path.Combine(pack, PackLayout.Scripts)).Count(), store.Broken.Count);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return (0, 0, 1); }
    }

    /// 牌子上的名字：文件夹叫 db（老布局 某模组\db、模组的服装·货架库）就写上一层的模组名，不然写文件夹自己的名字。
    internal static string LibName(string path)
    {
        var dir = Path.TrimEndingDirectorySeparator(path);
        var name = Path.GetFileName(dir);
        return name.Equals("db", StringComparison.OrdinalIgnoreCase) ? Path.GetFileName(Path.GetDirectoryName(dir) ?? "") : name;
    }

    /// 这台机器上 VisitAPI-Server 的 packs\：现在用的就是 VisitAPI-Server 下的包，就是它的上一层；不然到 user\mods 里找认得出的 VisitAPI-Server
    /// （认 DLL、名字兜底，同 QuestImages.RegistersMod）。都没有回空串（下拉卡说没找到、不给新建）。
    static string PacksDir(Workspace ws)
    {
        if (ws.HasQuestDb && QuestImages.IsPack(ws.QuestDb) && QuestImages.Registers(ws.QuestDb))
            return Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(ws.QuestDb)) ?? "";
        var mods = ws.EftRoot.Length == 0 ? "" : Path.Combine(ws.EftRoot, "SPT_Runtime", "user", "mods");
        if (mods.Length == 0 || !Directory.Exists(mods)) return "";
        var vs = Directory.GetDirectories(mods).OrderBy(x => x, StringComparer.OrdinalIgnoreCase).FirstOrDefault(QuestImages.RegistersMod);
        return vs == null ? "" : Path.Combine(vs, PackLayout.PacksDir);
    }

    /// POST /api/packs/new：名字先验（NameBad），再在 packs\ 下建这个包并换过去（SetQuestDb）。回新的任务库路径。
    static IResult New(Workspace ws, NewReq r)
    {
        var dir = PacksDir(ws);
        if (dir.Length == 0) return Results.BadRequest(new { error = "no_packs" });
        var name = (r.Name ?? "").Trim();
        if (NameBad(name, dir) is { } why) return Results.BadRequest(new { error = "bad_name", why, name });
        var full = Path.GetFullPath(Path.Combine(dir, name));
        // 名字验过了不该出这一层；再核一次，牢笼不靠一处
        if (!string.Equals(Path.GetDirectoryName(full), Path.TrimEndingDirectorySeparator(Path.GetFullPath(dir)), StringComparison.OrdinalIgnoreCase))
            return Results.BadRequest(new { error = "bad_name", why = "char", name });
        return ws.SetQuestDb(full) ? Results.Json(new { ok = true, dir = ws.QuestDb }) : Results.BadRequest(new { error = "bad_dir", path = full });
    }

    /// 新包的名字哪里不行（网页先验一遍，同一套规矩）：empty 空的、char 有 Windows 文件名的禁字或控制字符、dots 是 . / .. 或以点结尾（Win32 会把尾点剥掉）、
    /// reserved 是 Windows 保留的设备名（CON、NUL、COM1…，不分大小写，带扩展名也算）、exists packs\ 下已经有同名的（不分大小写）；行就回 null。
    internal static string? NameBad(string name, string dir) =>
        name.Length == 0 ? "empty"
        : name.IndexOfAny(Forbidden) >= 0 || name.Any(char.IsControl) ? "char"
        : name == "." || name == ".." || name.EndsWith('.') ? "dots"
        : Reserved.IsMatch(name.Split('.')[0].TrimEnd()) ? "reserved"
        : Directory.Exists(dir) && Directory.GetDirectories(dir).Any(d => Path.GetFileName(d).Equals(name, StringComparison.OrdinalIgnoreCase)) ? "exists"
        : null;

    /// Windows 保留的设备名：这种名字的文件夹建不出来、或建出来删不掉（只比第一个点前面那段）。
    static readonly System.Text.RegularExpressions.Regex Reserved =
        new(@"\A(CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])\z", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant);
}
