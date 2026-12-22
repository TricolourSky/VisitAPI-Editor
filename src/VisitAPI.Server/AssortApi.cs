using System.Text.Json.Nodes;
using VisitAPI.Quests;

namespace VisitAPI.Server;

/// 商人货架的接口。和 bot 外观一样住在 <某个mod>\db 这个根下面。
public static class AssortApi
{
    /// items.json 有 18.7MB，每个请求重解一次会明显卡。按路径缓存住，换游戏目录才重建。
    /// 路径和实例整体换掉，免得并发请求把两者配错对。
    static (string Path, ItemIndex Index)? _idx;
    static ItemIndex Idx(Workspace ws)
    {
        var cur = _idx;
        var key = ws.SptData + "|" + ws.EftRoot;   // 模组物品跟着游戏根走，换了游戏目录也要重建
        if (cur is { } c && c.Path == key) { c.Index.Refresh(); return c.Index; }
        var made = (key, new ItemIndex(ws.SptData, ws.EftRoot));
        made.Item2.Refresh();
        _idx = made;
        return made.Item2;
    }

    /// 挂货架页的接口（/api/assort、/api/assort/tpl、两种图）。
    public static void Map(WebApplication app, Workspace ws)
    {
        app.MapGet("/api/assort", () => List(ws));
        // 某个 tpl 的容器信息：界面选中商品后要知道"这是不是容器、能装什么、装几个"
        app.MapGet("/api/assort/tpl", (string? id) => Tpl(ws, id));
        app.MapPost("/api/assort", (SaveReq r) => Save(ws, r));
        MapImages(app, ws);
    }

    /// GET /api/assort：内容库里的货架文件、摊平后的货架表、用到的 tpl 的展示信息、校验结果；没定内容库就回候选让界面挑。
    static IResult List(Workspace ws)
    {
        if (!ws.HasModDb) return Results.Json(ModsApi.NeedPick(ws));
        var stamp = Stamp(ws);
        var store = Load(ws);
        if (stamp != Stamp(ws)) return Results.Json(new { error = "stale" }, statusCode: 409);
        return Results.Json(new
        {
            ok = true,
            dir = ws.ModDb,
            stamp,
            brokenFiles = store.Broken.Keys,
            files = store.Files.OrderBy(x => x.Key, StringComparer.OrdinalIgnoreCase)
                               .ToDictionary(x => x.Key, x => (JsonNode?)x.Value),
            // 货架上用到的那些 tpl 的展示信息：名字 / 占格 / 分类图标。
            // 只送用到的那几十条，不是整张 4288 件的表 —— 那张表另有 /api/quests/items 给选择器用。
            tpls = TplRows(ws, store),
            // 摊平后的视图：一条 = 一个商人的一份货架，界面直接照着列
            schemes = store.All().Select(a => new
            {
                file = a.File, kind = a.Kind, trader = a.TraderKey,
                count = AssortStore.Roots(a.Scheme).Count,
            }),
            issues = AssortValidator.Run(store, Idx(ws)),
        });
    }

    /// GET /api/assort/tpl：某个 tpl 的容器信息 —— 堆叠槽（叫什么、最多装几个、能装什么）和配件槽；查不到回 ok:false。
    static IResult Tpl(Workspace ws, string? id)
    {
        var def = id == null ? null : Idx(ws).Get(id);
        if (def == null) return Results.Json(new { ok = false });
        return Results.Json(new
        {
            ok = true,
            name = def.Name,
            stack = def.Stack.Select(s => new { s.Name, s.Max, filter = s.Filter }),
            mods = def.Mods.Select(s => new { s.Name, s.Required }),
        });
    }

    /// 货架页的两种图：分类图标、商人头像。
    static void MapImages(WebApplication app, Workspace ws)
    {
        // 分类图标的字节。⚠️ 不能挂在 /api 下面：那道闸门要 X-Token 头，而 <img src> 发不了自定义头，
        // 所以和 /media、/look 一样把令牌走查询串。只收裸文件名，路径在服务端拼（见 SptData.IconPath）。
        app.MapGet("/hbimg", (HttpContext ctx, string? name, string? t) =>
        {
            if (t != ws.Token) return Results.StatusCode(403);
            var full = ws.Spt().IconPath(name ?? "");
            return full == null ? Results.NotFound() : Cached(ctx, full);   // IconPath 只认 .png
        });

        // 商人头像的字节。同样走查询串带令牌（<img src> 发不了自定义头）。头像只会是 .png / .jpg（见 AvatarPath）；
        // 作者自己那张（模组 res\ 里的）可能中途换图，不缓存
        app.MapGet("/avimg", (HttpContext ctx, string? id, string? t) =>
        {
            if (t != ws.Token) return Results.StatusCode(403);
            if (AvatarPath(ws, id ?? "") is not { } a) return Results.NotFound();
            return a.Spt ? Cached(ctx, a.Path) : Results.File(a.Path, Media.Mime(a.Path));
        });
    }

    /// SPT 自带的图（分类图标、原版商人头像）允许浏览器缓存：网址带每次启动的令牌，下次启动自然作废；别的回应一律 no-store（FileApi 的闸门）。
    static IResult Cached(HttpContext ctx, string full)
    {
        ctx.Response.Headers.CacheControl = "private, max-age=86400";
        return Results.File(full, Media.Mime(full));
    }

    /// 商人头像在硬盘上的位置，先自制后原版：作者自己那张（base.json 的 avatar 是网址，真图在模组 res\ 等目录，只按文件名找；
    /// 只认这个模组自己的商人，不然 WTT 多商人清单里别人的头像也会被顶成这张）→ SPT 自带的 12 张（文件名就是商人 id）。
    /// 都没有回 null，界面退回剪影；Spt = 是 SPT 自带的那张（允许缓存）。
    static (string Path, bool Spt)? AvatarPath(Workspace ws, string id)
    {
        if (ModAvatar(ws, id) is { } mine) return (mine, false);
        return ws.Spt().TraderAvatar(id) is { } spt ? (spt, true) : null;
    }

    static string? ModAvatar(Workspace ws, string id)
    {
        if (id.Length == 0 || !ws.HasModDb) return null;
        var (baseId, avatar) = AssortStore.BaseInfo(ws.ModDb);
        if (baseId != id || avatar.Length == 0) return null;
        // avatar 是网址不是路径，只取最后一段当文件名，顺手把目录穿越掐掉
        var name = Path.GetFileName(avatar.Replace('\\', '/'));
        if (name.Length == 0 || name.Contains("..")) return null;
        if (!name.EndsWith(".png", StringComparison.OrdinalIgnoreCase) &&
            !name.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase)) return null;
        var root = Path.GetDirectoryName(Path.GetFullPath(ws.ModDb));   // <模组>\db 的上一层
        if (root == null) return null;
        foreach (var sub in new[] { "res", "images", "" })
        {
            var p = Path.Combine(root, sub, name);
            if (File.Exists(p)) return p;
        }
        return null;
    }

    /// 货架里出现过的每个 tpl 一行：中英名、占格、分类图标文件名。
    static object[] TplRows(Workspace ws, AssortStore store)
    {
        var spt = ws.Spt();
        var idx = Idx(ws);
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var a in store.All())
            foreach (var it in AssortStore.Items(a.Scheme))
            {
                var tpl = ReadOnlyJson.Str(it, "_tpl");   // `"_tpl": 123` 这种脏数据别让整个货架页 500
                if (tpl.Length > 0) ids.Add(tpl);
            }
        return ids.Select(id =>
        {
            var row = spt.ItemOf(id);
            var def = idx.Get(id);
            return (object)new
            {
                id,
                // 文案缺了就退回模板内部名（wild_head_3 这种反而好搜），别只显示一串十六进制
                zh = Pick(row?.Zh, def?.Name, id),
                en = Pick(row?.En, def?.Name, id),
                w = def?.W ?? 1, h = def?.H ?? 1,
                icon = spt.IconOf(id),
                box = idx.IsStackBox(id),           // 弹药盒那种"买了必须带货"的容器
            };
        }).ToArray();
    }

    /// 取第一个非空白的。原版大量文案键"在但值是空串"，所以不能用 ?? 。
    static string Pick(params string?[] xs) =>
        xs.FirstOrDefault(x => !string.IsNullOrWhiteSpace(x)) ?? "";

    static AssortStore Load(Workspace ws) { var s = new AssortStore(ws.ModDb); s.Load(); return s; }

    static string Stamp(Workspace ws)
    {
        var files = new List<string>();
        var single = Path.Combine(ws.ModDb, "assort.json");
        if (File.Exists(single)) files.Add(single);
        var dir = Path.Combine(ws.ModDb, AssortStore.WttDir);
        if (Directory.Exists(dir)) files.AddRange(Directory.GetFiles(dir, "*.json"));
        return FileStamp.Files(ws.ModDb, files);
    }

    static IResult Save(Workspace ws, SaveReq r)
    {
        if (!ws.HasModDb) return Results.BadRequest(new { error = "no_mod_db", dir = ws.ModDb });
        if (SaveSteps.StaleCheck(r.Stamp, r.Force, ws.ModDb, () => Stamp(ws), out var acceptedStamp) is { } refused) return refused;

        var store = Load(ws);
        foreach (var (name, content) in r.Files ?? [])
        {
            if (Bad(ws, name)) return Results.BadRequest(new { error = "bad_name", name });
            if (store.Broken.ContainsKey(name)) return Results.BadRequest(new { error = "broken_file", name });
            if (SaveSteps.CaseClash(name, store.Files.Keys, (r.Files ?? []).Keys) is { } clash) return clash;
            store.Files[name] = SaveSteps.MergeBase(name, content, r.BaseFiles, store.Files);
        }
        // ⚠️ 非法 id 一律不许落盘（别的校验都是存下去、界面上提示）：键不是 24 位十六进制，
        // SPT 读这份文件时就抛、服务端起不来（见 AssortValidator.FatalId）。只查这次真要写的那几份。
        if (AssortValidator.FatalId(store, (r.Files ?? []).Keys) is { } bad)
            return Results.BadRequest(new { error = "bad_id", file = bad.File, id = bad.Id });
        var batch = new FileBatch();
        foreach (var name in (r.Files ?? []).Keys) store.SaveFile(name, batch);   // 只往 batch 里塞，还没落盘：stamp 在提交前查一次就够
        if (acceptedStamp != Stamp(ws)) return Results.Json(new { error = "stale" }, statusCode: 409);
        if (SaveSteps.Commit(batch, "assort") is { } failed) return failed;

        var fresh = Load(ws);
        return Results.Json(new { ok = true, stamp = Stamp(ws), issues = AssortValidator.Run(fresh, Idx(ws)) });
    }

    /// 只收两种落点：根下的 assort.json，或 CustomAssortSchemes 里的 .json。别的一律拒。
    static bool Bad(Workspace ws, string name)
    {
        if (!name.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) return true;
        if (name.Equals("assort.json", StringComparison.OrdinalIgnoreCase)) return false;
        if (!name.StartsWith(AssortStore.WttDir + "/", StringComparison.OrdinalIgnoreCase)) return true;
        var leaf = name[(AssortStore.WttDir.Length + 1)..];
        return !SafeName.Ok(leaf) || ws.ResolveMod(Path.Combine(AssortStore.WttDir, leaf)) == null;
    }

    /// 存盘的请求体：快照、确认覆盖、要写的文件、打开时那份（基线）。BOT 服装（BotApi）也用这一份。
    public sealed record SaveReq(string? Stamp, bool Force, Dictionary<string, JsonObject>? Files, Dictionary<string, JsonObject>? BaseFiles = null);
}
