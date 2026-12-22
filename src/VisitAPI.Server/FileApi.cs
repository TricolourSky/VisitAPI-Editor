using System.Text.Json.Nodes;
using VisitAPI.Packs;
using VisitAPI.Quests;
using VisitAPI.Script;

namespace VisitAPI.Server;

/// 文件相关的接口。全部要求带令牌，全部走 Workspace 的路径牢笼。
public static class FileApi
{
    /// 剧本的乐观锁指纹：.dlg 连同它的各语言 .loc 一捆算（只改了译文也是「别处改过」），按字符串来回（见 GET /api/dlg 的注释）；
    /// 4.1.6 剧本就地转换（ConvertApi）认的也是这一个。
    internal static string Stamp(string full) => FileStamp.Files(full, ScriptFiles.Bundle(full));

    /// 任务 id → 任务名（任务 json 的 QuestName）：选项挂了文件头还没有别名的任务时，写手拿它起别名（同转换器）。
    /// 任务库第一次真要查名字时才读（源码抽屉每次编辑后 250ms 就渲染一次，绝大多数时候一个新挂的任务都没有），读一次就记住，同一次请求里再查不重读。
    public static Func<string, string?> QuestNames(Workspace ws)
    {
        if (!ws.HasQuestDb) return _ => null;
        QuestStore? store = null;
        return id =>
        {
            if (store == null) { store = new QuestStore(ws.QuestDb); store.Load(); }
            return store.Owner.TryGetValue(id, out var f) && store.Files[f][id] is JsonObject q
                   && q["QuestName"] is JsonValue v && v.TryGetValue<string>(out var n) && n.Trim().Length > 0 ? n : null;
        };
    }

    /// 按接口分几组挂。⚠️ 顺序要紧：两道闸门（排队、令牌）先挂。
    public static void Map(WebApplication app, Workspace ws)
    {
        MapGuards(app, ws);
        MapWorkspace(app, ws);
        MapList(app, ws);
        MapAssets(app, ws);
        MapDlg(app, ws);
        MapBuild(app, ws);
        MapQuestKinds(app, ws);
        MapMotions(app, ws);
        MapCast(app, ws);
    }

    /// 每个请求：报错语言照网页带来的 X-Lang（界面语言，没带 = 系统语言，见 Compiler.Lang）；不许被别的页面套进 iframe、不缓存、一次只处理一个（排队锁）；/api/* 先验令牌。
    /// 不排队的：/live 长连接；只读文件的 /media（播长视频背景时那条响应要等视频整个读完，排在锁里就把保存、ping、换页全堵住）和 /ui/*（界面资源；
    /// /ui/*.html 要读偏好，偏好自己有锁）；/api/pick（选文件窗口开着时作者可能半天不点；只读写偏好，令牌照验）。它们不碰任务库的数据、不碰 SptData。
    /// ⚠️ /hbimg、/avimg 走 ws.Spt()（没加锁的缓存），要留在锁里。
    static void MapGuards(WebApplication app, Workspace ws)
    {
        // 先定这一个请求的报错语言（编译器 / 转换器 / 后台的话都照它）；没接住的异常：栈记进日志再抛（ASP.NET 自己的日志清掉了，不记的话页面只收到一个空 500，日志里一个字都没有）；页面走了（取消）不算
        app.Use(async (ctx, next) =>
        {
            VisitAPI.Compiler.Lang.Request = ctx.Request.Headers["X-Lang"].ToString() switch { "en" => true, "zh" => false, _ => null };
            try { await next(); }
            catch (Exception e) when (e is not OperationCanceledException) { Program.Log($"[{ctx.Request.Method} {ctx.Request.Path}] 没接住的错误 / unhandled error:{Environment.NewLine}{e}"); throw; }
        });
        var requests = new SemaphoreSlim(1, 1);
        app.Use(async (ctx, next) =>
        {
            ctx.Response.Headers["X-Frame-Options"] = "DENY";
            ctx.Response.Headers["Content-Security-Policy"] = "frame-ancestors 'none'";
            ctx.Response.Headers["Cache-Control"] = "no-store";
            if (ctx.Request.Path == "/live" || ctx.Request.Path == "/media" || ctx.Request.Path.StartsWithSegments("/ui") || ctx.Request.Path == "/api/pick")
            { await next(); return; }
            await requests.WaitAsync(ctx.RequestAborted);
            try { await next(); }
            finally { requests.Release(); }
        });
        // 令牌闸门：/api/* 一律先验令牌（/api/ping 除外——它不碰文件，只用来判断页面还开着）
        app.Use(async (ctx, next) =>
        {
            // ⚠️ 路由匹配不分大小写，这里的前缀判断也必须不分：区分大小写的话请求 `/API/…` 就能绕过令牌。
            var p = ctx.Request.Path.Value ?? "";
            if (p.StartsWith("/api/", StringComparison.OrdinalIgnoreCase) &&
                !p.Equals("/api/ping", StringComparison.OrdinalIgnoreCase) &&
                ctx.Request.Headers["X-Token"] != ws.Token)
            {
                ctx.Response.StatusCode = 403;
                await ctx.Response.WriteAsync("bad token");
                return;
            }
            await next();
        });
    }

    /// 工作区（剧本所在的目录，跟着内容包走，只读）、界面偏好。
    static void MapWorkspace(WebApplication app, Workspace ws)
    {
        app.MapGet("/api/workspace", () => Results.Json(new
        {
            root = ws.Root,
            ok = ws.HasRoot,
            build = Program.BuildStamp(),
            // 背景卡用它解释"为什么没背景"：是包里没有 images\dialogue，还是目录真的空
            hasBg = ws.HasRoot && Directory.Exists(ws.ResolveQuest(PackLayout.DialogueImages)),
            // 数据文件夹（设置 · 日志 · 备份）：「介绍」页最后一行要它，备份列表读不动时那一行照样有路径和「打开」
            data = AppFolder.Dir,
        }));

        // 界面偏好（语言/主题/指针/引导/源码窗位置）。为什么不落 localStorage 见 Workspace.Prefs。
        app.MapPost("/api/pref", (PrefReq r) =>
            ws.SetPref(r.Key ?? "", r.Value ?? "") ? Results.Json(new { ok = true })
                : Results.BadRequest(new { error = "bad_pref", key = r.Key }));
    }

    /// 列目录：只回子目录和剧本文件，别的不关我们的事也没必要暴露。
    static void MapList(WebApplication app, Workspace ws)
    {
        // `.dlg.demo` 也列：4.1 插件带的示例是这个后缀（5.0 没人发 .dlg.demo），有人拷进来时不列会以为目录是空的。
        app.MapGet("/api/list", (string? dir) =>
        {
            var full = ws.Resolve(dir ?? "");
            if (full == null || !Directory.Exists(full)) return Results.BadRequest(new { error = VisitAPI.Compiler.Lang.L("路径无效", "Invalid path") });
            var rel = Path.GetRelativePath(ws.Root, full);
            return Results.Json(new
            {
                dir = rel == "." ? "" : rel.Replace('\\', '/'),
                dirs = Directory.GetDirectories(full).Select(Path.GetFileName).OrderBy(x => x),
                files = Directory.GetFiles(full)
                        .Where(f => f.EndsWith(".dlg", StringComparison.OrdinalIgnoreCase)
                                 || f.EndsWith(".dlg.demo", StringComparison.OrdinalIgnoreCase))
                        .Select(f => new FileInfo(f)).OrderBy(f => f.Name)
                        .Select(f => new
                        {
                            name = f.Name,
                            size = f.Length,
                            demo = f.Name.EndsWith(".demo", StringComparison.OrdinalIgnoreCase),
                        }),
            });
        });
    }

    /// 素材：背景 / 声音 / 抉择窗的图（清单和本体），都在选中的内容包里（不是包就没有）。
    static void MapAssets(WebApplication app, Workspace ws)
    {
        // 素材清单：背景（图片 + 视频）在 <包>\images\dialogue、音频在 <包>\audio、关键抉择窗的图在 <包>\images\choices
        // （插件 ChoiceWindow 按「键名_yes.png / 键名_no.png」读，只收图片）—— 和服务端发给游戏的是同几个目录，所以编辑器里能选的，游戏里就一定找得到
        // （声音只有 WAV 出声，见 Media.IsAudio）。
        app.MapGet("/api/assets", () => Results.Json(new
        {
            bg = Scan(PackLayout.DialogueImages, f => Media.IsMedia(f) && !Media.IsAudio(f)),
            audio = Scan(PackLayout.Audio, Media.IsAudio),
            choices = Scan(PackLayout.ChoiceImages, f => Media.IsMedia(f) && !Media.IsAudio(f) && !Media.IsVideo(f)),
        }));

        object[] Scan(string sub, Func<string, bool> keep)
        {
            var dir = ws.HasRoot ? ws.ResolveQuest(sub) : null;
            if (dir == null || !Directory.Exists(dir)) return Array.Empty<object>();
            return Directory.GetFiles(dir, "*", new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint }).Where(keep).Select(f => new FileInfo(f)).OrderBy(f => f.Name)
                .Select(object (f) => new { name = Path.GetRelativePath(dir, f.FullName).Replace('\\', '/'), video = Media.IsVideo(f.Name) })
                .ToArray();
        }

        // 素材本体：path 是包里的相对路径（images/dialogue/x.png、images/choices/x_yes.png、audio/x.wav），钉死在包里。
        // <img>/<video> 的 src 没法带自定义头，所以令牌走查询串。enableRangeProcessing 必须开——不支持 Range 请求，浏览器就不给你播 mp4。
        // t 可空：声明成必填时缺参数被框架挡成 400，和 /qimg 一样回 403 才是这里该说的话
        app.MapGet("/media", (string path, string? t) =>
        {
            if (t != ws.Token) return Results.StatusCode(403);
            var full = ws.HasRoot ? ws.ResolveQuest(path) : null;
            if (full == null || !File.Exists(full) || !Media.IsMedia(full)) return Results.NotFound();
            return Results.File(full, Media.Mime(full), enableRangeProcessing: true);
        });
    }

    /// 剧本：读（后台读成模型）、存（收模型，后台写）。
    static void MapDlg(WebApplication app, Workspace ws)
    {
        app.MapGet("/api/dlg", (string path) =>
        {
            // ⚠️ 只读剧本（.dlg 和 4.1 示例的 .dlg.demo）：这个口子把文件原文吐给浏览器，不限后缀就是"读工作区任意文件"
            if (!path.EndsWith(".dlg", StringComparison.OrdinalIgnoreCase) && !path.EndsWith(".dlg.demo", StringComparison.OrdinalIgnoreCase))
                return Results.BadRequest(new { error = "bad_name", name = path });
            var full = ws.Resolve(path);
            if (full == null || !File.Exists(full)) return Results.NotFound(new { error = VisitAPI.Compiler.Lang.L("文件不存在", "File not found") });
            // 后台读（5.0 新语法，读法就是编译器那一份），网页拿到的是读好的模型（doc）；原文 text 只给人看。
            // stamp：存盘时带回来做乐观锁。⚠️ 必须是字符串（指纹是一长串十六进制，当数字过 JS 会丢精度 → 每次存都 409）
            var doc = ScriptFiles.Load(full);
            var text = ScriptFiles.Text(full).TrimStart((char)0xFEFF);
            var stamp = Stamp(full);
            // doc.old = 4.1.6 的旧写法：不硬读。.dlg 在内存里转成 5.0，doc 换成转换后的样子（只能看），另带 convert 报告，网页给「转换成 5.0」按钮；
            // .dlg.demo 不转（转换只写 .dlg），网页说一句「要先转换」
            if (doc.Old && path.EndsWith(".dlg", StringComparison.OrdinalIgnoreCase)) return ConvertApi.InWorkspace(ws, full, path, text, stamp);
            return Results.Json(new { path, root = ws.Root, text, stamp, doc });
        });
        // 存盘：收模型，不收文本。文本一律由后台的写手生成（.dlg 和各语言 .loc 一起），网页不拼剧本。
        app.MapPost("/api/dlg", (string path, string? stamp, string? root, bool? force, SDoc doc) =>
        {
            var full = ws.Resolve(path);
            if (full == null) return Results.BadRequest(new { error = "bad_path" });
            // 路径牢笼只管"别写出工作区"，管不了"别写坏工作区里别的文件"。这条闸门顺带也挡住了 `.dlg.demo`（示例，游戏不读）
            if (!path.EndsWith(".dlg", StringComparison.OrdinalIgnoreCase))
                return Results.BadRequest(new { error = "bad_name", name = path });
            // 乐观锁：打开之后文件被别处改过（另一个窗口、/api/quests/link、记事本）就先问一句，别默默盖掉
            if ((root != null && FileStamp.Root(root) != FileStamp.Root(ws.Root)) ||
                (stamp != null && !FileStamp.SameRoot(stamp, full)))
                return Results.Json(new { error = "workspace_changed" }, statusCode: 409);
            // 右半边：打开后文件在盘上被改名 / 删掉。带旧 stamp 的保存先问一句；确认覆盖（force）就当新文件落盘
            var exists = File.Exists(full);
            var stale = exists
                ? stamp == null || (force != true && Stamp(full) != stamp)   // 有文件：没带 stamp（当新文件存，却撞上已有的），或者打开后被改过、没确认覆盖
                : stamp != null && force != true;                            // 文件没了：打开时还在（带着 stamp），没确认覆盖
            if (stale) return Results.Json(new { error = "stale" }, statusCode: 409);
            // 原因必须说出来：写手抛一次、目录被删、文件只读、被别的程序占着，界面上不能只剩一个 "500"
            try { return Save(ws, full, doc); }
            catch (Exception e) { return Fail("[dlg] 保存失败 / save failed: " + path, e, path); }
        });
    }

    /// 保存即编译，和「查看 .dlg」的预览。
    static void MapBuild(WebApplication app, Workspace ws)
    {
        // 保存即编译：页面每次保存做完（剧本、任务库、任务页挂接）调一次。工作区所有剧本一起编进选中的内容包，
        // 全过才写，有一份没过一个文件都不写（游戏里保持上一次的），见 ScriptBuild。5.0 的对话是服务端数据：编完要重启 SPT 服务端才生效
        app.MapPost("/api/build", () =>
        {
            if (!ws.HasRoot) return Results.Json(new ScriptBuild.Outcome { Skipped = "no_workspace" });
            if (!ws.HasQuestDb) return Results.Json(new ScriptBuild.Outcome { Skipped = "no_pack" });
            try
            {
                var o = ScriptBuild.Run(ws.Root, ws.QuestDb, id => IsStock(ws, id));
                // 文件读不动 / 写不进（被别的程序占着之类）回的是 failed 的 JSON，不是 500：原因照样记进日志
                if (o.Failed != null) Program.Log("[build] 编译时读写文件出错 / build file error: " + o.Failed);
                return Results.Json(o);
            }
            catch (Exception e) { return Fail("[build] 编译失败 / build failed:", e, null); }
        });

        // 只渲染不落盘：界面上"查看 .dlg"要看的就是这份将要写进文件的文本 —— 所以和存盘一样先给新挂的任务起别名、补 addon
        // （不然预览里是 24 位 id、存进去的却是别名）。doc 是这次请求自己的一份，改了不影响页面
        app.MapPost("/api/dlg/render", (SDoc doc) =>
        {
            try
            {
                ScriptSave.AddAliases(doc, QuestNames(ws));
                if (StockAddon(ws, doc) is { Ok: true }) ScriptSave.AddAddon(doc);   // 存盘会补的 addon 行，预览里也有
                return Results.Json(new { text = ScriptWrite.Dlg(doc) });
            }
            catch (Exception e) { return Fail("[dlg] 渲染失败 / render failed:", e, null); }
        });
    }

    /// 触发点卡：任务库里每条任务的分类 —— 是不是一章 / 章节任务、「完成任务」会走哪条路、任务自己的「到达」目标。
    /// 判法就是编译器那一份（ScriptQuests → QuestKinds），卡上说的就是编出来的样子。出错回 ok:false（网页按「查不到」说），不给 500
    static void MapQuestKinds(WebApplication app, Workspace ws) => app.MapGet("/api/dlg/questkinds", () =>
    {
        try { return Results.Json(new { ok = ws.HasQuestDb, quests = ws.HasQuestDb ? ScriptQuests.Kinds(ws.QuestDb) : new Dictionary<string, ScriptQuests.Kind>() }); }
        catch (Exception e)
        {
            Program.Log("[dlg] 任务分类读不动 / quest kinds failed:" + Environment.NewLine + e);
            return Results.Json(new { ok = false, quests = new Dictionary<string, ScriptQuests.Kind>() });
        }
    });

    /// 台词的原版动作 / 语音卡：这个商人原版的动作、语音、用它们的原版台词，和服务端开服时填的同一个口径（NativeMotions）。
    /// 只读 SPT_Data，按文件指纹缓存；自定义商人（原版对话表里没有他）两个空表。
    static void MapMotions(WebApplication app, Workspace ws) =>
        app.MapGet("/api/dlg/motions", (string? trader) => Results.Json(NativeMotions.Of(ws.SptData, trader ?? "")));

    /// 路线图的入口：藏身处角色（内容包 hideout\*.json，作者手写）对着她按 F 从这份剧本的哪些节点开口（PackCast）。没选内容包 = 空表
    static void MapCast(WebApplication app, Workspace ws) =>
        app.MapGet("/api/dlg/cast", (string? script) => Results.Json(new { nodes = ws.HasQuestDb ? PackCast.Nodes(ws.QuestDb, script ?? "") : new List<string>() }));

    /// 剧本连同译文一起存：盘上那份编辑器放不进界面（旧写法 / 一节点几句台词…）就不碰；
    /// 写手写好之后读回来核对，读回来变样的点名拒存（见 ScriptSave）；.dlg 和各 .loc 一个 FileBatch（一起成功或一起退回，各留一代备份）。
    static IResult Save(Workspace ws, string full, SDoc doc)
    {
        var cur = File.Exists(full) ? ScriptFiles.Load(full) : null;
        if (cur != null && (cur.Old || cur.Locked.Count > 0)) return Results.BadRequest(new { error = "unsafe_source" });
        // 原版商人的剧本没写 addon：能加话的替作者补上（回包带商人名，页面说一句），加不了的不存（原版不支持给他加对话）
        var stock = StockAddon(ws, doc);
        if (stock is { Ok: false } no) return Results.BadRequest(new { error = "addon_no", name = no.Name });
        if (stock != null) ScriptSave.AddAddon(doc);
        // 网页存盘的请求体是白名单（dlgedit.docJson），不带 .loc 里「对不上的译文」那一段的小标题：从盘上那份补上，
        // 不然改了别处一存，旧说法的标题行照样换成新说法
        doc.LocKeepHead ??= [];
        if (cur != null) foreach (var (lang, kh) in cur.LocKeepHead) doc.LocKeepHead.TryAdd(lang, kh);
        var built = ScriptSave.Build(doc, Path.GetFileNameWithoutExtension(full), ScriptFiles.Locs(full).Select(x => x.Lang), QuestNames(ws));
        if (built.Bad.Count > 0) return Results.BadRequest(new { error = "bad_text", where = built.Bad });
        // 目录被删/改名过就补一个：打开时还在，存的时候没了，不该让作者丢掉这一次修改
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        TextFile.WriteScript(full, built);
        // 新挂的任务起了别名（文件头多了 quest 行）：别名表和文件头带回去，页面跟上，卡上显示的就是存进去的写法；补了 addon 的同理（addon = 商人名）
        return Results.Json(new { ok = true, stamp = Stamp(full), alias = doc.Alias, aliasOrder = doc.AliasOrder, headRaw = doc.HeadRaw, addon = stock?.Name });
    }

    /// 剧本商人是原版商人（SPT_Data\traders 里有）、文件头没写 addon：回（能不能加话，trader 行写的名字）；别的情况回 null。
    static (bool Ok, string Name)? StockAddon(Workspace ws, SDoc doc)
    {
        if (doc.Addon || doc.Trader is not { } id || !IsStock(ws, id)) return null;
        var name = string.IsNullOrWhiteSpace(doc.Name) ? id : doc.Name.Trim();
        return (NativeDialogues.AddonTraders(ws.SptData).Contains(id), name);
    }

    /// 这个商人 id 是不是原版商人（SPT_Data\traders\<id>\base.json 在）。只看商人那一个文件夹，不刷整个 SPT 数据
    /// （预览每改一下就调一次；保存即编译拿它提醒没写 addon 的原版商人剧本）。
    static bool IsStock(Workspace ws, string id) =>
        QuestValidator.IsMongoId(id) && ws.SptData.Length > 0 && File.Exists(Path.Combine(ws.SptData, "traders", id, "base.json"));

    /// 出错的那一下：栈记进数据文件夹里的 visitapi-editor.log（AppFolder；窗口模式没有控制台，写 Console 等于没记），
    /// 回 500 + 一句作者看得懂的原因（Reason）。what 是日志里的第一行；4.1.6 转换 / 导入（ConvertApi）也用它。
    internal static IResult Fail(string what, Exception e, string? path)
    {
        Program.Log(what + Environment.NewLine + e);
        return Results.Text(Reason(e, path), "text/plain; charset=utf-8", statusCode: 500);
    }

    /// 把异常翻成作者看得懂的一句话。认不出来的照抄原文——总好过一个 500。
    static string Reason(Exception e, string? path) => e switch
    {
        UnauthorizedAccessException => $"没有写入权限（文件可能是只读的）/ no write permission (read-only?): {path}",
        DirectoryNotFoundException => $"目录不在了 / folder is gone: {path}",
        IOException => $"文件被占用或写入失败 / file is in use or the write failed: {path} — {e.Message}",
        _ => e.Message,
    };

    /// 只带一个路径的请求体：换任务库（QuestApi）、换内容库（ModsApi）共用这一份。
    public record RootReq(string Path);
    public record PrefReq(string? Key, string? Value);
}
