namespace VisitAPI.Server;

/// 内容库（BOT 外观 / 商人货架住的那个模组 db 目录）的选择接口：恰好 1 个候选直接用（Program 启动时就选好），2 个以上界面弹窗挑，一个都没有让作者填路径。
/// 探测按标志目录（WTT 约定的 CustomBotLoadouts / assort.json / CustomClothing）认、不按模组名认，照它写的模组都认得出（见 Quests.ModLooks.ScanRoots）。
public static class ModsApi
{
    /// 没定内容库时给界面的回包：带上候选，界面照着弹窗或让人填路径。
    public static object NeedPick(Workspace ws) => new { ok = false, need = "pick", dir = ws.ModDb, eft = ws.EftRoot, found = Found(ws) };

    public static void Map(WebApplication app, Workspace ws)
    {
        app.MapGet("/api/mods", () => Results.Json(new { ok = ws.HasModDb, dir = ws.ModDb, eft = ws.EftRoot, found = Found(ws), cur = Cur(ws) }));

        app.MapPost("/api/mods", (FileApi.RootReq r) =>
            ws.SetModDb(r.Path)
                ? Results.Json(new { ok = true, dir = ws.ModDb })
                : Results.BadRequest(new { error = "bad_dir", path = r.Path }));
    }

    /// 这台机器上探测到的内容库候选（换库弹窗照着列）：路径、模组名、里面有没有 BOT 外观 / 货架 / 服装。
    static IEnumerable<object> Found(Workspace ws) =>
        ws.ScanModRoots().Select(object (x) => new { path = x.Path, mod = x.Mod, bots = x.Bots, assorts = x.Assorts, looks = x.Looks });

    /// 现在用的那个库（顶栏牌子写它的名字、换库卡标「当前」），和 Found 一行同一个样子；还没选是 null，数不动（没权限）就只给名字和路径。
    static object? Cur(Workspace ws)
    {
        if (!ws.HasModDb) return null;
        var name = PackApi.LibName(ws.ModDb);
        try
        {
            var x = Quests.ModLooks.Describe(ws.ModDb, name);
            return new { path = x.Path, mod = x.Mod, bots = x.Bots, assorts = x.Assorts, looks = x.Looks };
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return new { path = ws.ModDb, mod = name, bots = 0, assorts = 0, looks = false }; }
    }
}
