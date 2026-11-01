using VisitAPI.Dialog;

namespace VisitAPI.Server;

/// <summary>文件相关的接口。全部要求带令牌，全部走 Workspace 的路径牢笼。</summary>
public static class FileApi
{
    /// <summary>.dlg 的乐观锁指纹：修改时间的 Ticks，**按字符串**来回（见 GET /api/dlg 的注释）</summary>
    static string Stamp(string full) => FileStamp.Of(full, File.ReadAllBytes(full));

    public static void Map(WebApplication app, Workspace ws)
    {
        var requests = new SemaphoreSlim(1, 1);
        app.Use(async (ctx, next) =>
        {
            ctx.Response.Headers["X-Frame-Options"] = "DENY";
            ctx.Response.Headers["Content-Security-Policy"] = "frame-ancestors 'none'";
            ctx.Response.Headers["Cache-Control"] = "no-store";
            if (ctx.Request.Path == "/live") { await next(); return; }
            await requests.WaitAsync(ctx.RequestAborted);
            try { await next(); }
            finally { requests.Release(); }
        });
        // 令牌闸门：/api/* 一律先验令牌（/api/ping 除外——它不碰文件，只用来判断页面还开着）
        app.Use(async (ctx, next) =>
        {
            // ⚠️ 路由匹配不分大小写，这里的前缀判断也必须不分：原来 `StartsWith("/api/")` 区分大小写，
            // 请求 `/API/quit` 就能绕过令牌把编辑器关掉（2026-09-08 审查）。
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

        app.MapGet("/api/workspace", () => Results.Json(new
        {
            root = ws.Root,
            ok = ws.HasRoot,
            build = Program.BuildStamp(),
            // 界面用这两个解释"为什么没素材"：是工作区没指对，还是目录真的空
            hasBg = ws.HasRoot && Directory.Exists(ws.Resolve("backgrounds")!),
            hasAudio = ws.HasRoot && Directory.Exists(ws.Resolve("audio")!),
        }));

        app.MapPost("/api/workspace", (RootReq r) =>
            ws.SetRoot(r.Path) ? Results.Json(new { root = ws.Root, ok = true })
                               : Results.BadRequest(new { error = "目录不存在: " + r.Path }));

        // 界面偏好（语言/主题/指针/引导/源码窗位置）。为什么不落 localStorage 见 Workspace.Prefs。
        app.MapPost("/api/pref", (PrefReq r) =>
            ws.SetPref(r.Key ?? "", r.Value ?? "") ? Results.Json(new { ok = true })
                : Results.BadRequest(new { error = "bad_pref", key = r.Key }));

        // 列目录：只回子目录和剧本文件，别的不关我们的事也没必要暴露。
        // `.dlg.demo` 也列出来——插件带的示例就是这个后缀，不列的话用户会以为目录是空的。
        app.MapGet("/api/list", (string? dir) =>
        {
            var full = ws.Resolve(dir ?? "");
            if (full == null || !Directory.Exists(full)) return Results.BadRequest(new { error = "路径无效" });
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
                            mtime = f.LastWriteTimeUtc,
                            demo = f.Name.EndsWith(".demo", StringComparison.OrdinalIgnoreCase),
                        }),
            });
        });

        // 素材清单：背景在 <工作区>\backgrounds、音频在 <工作区>\audio —— 和插件读的是同两个目录，
        // 所以编辑器里能选的，游戏里就一定找得到。
        // 10-16：choices\ 是关键抉择窗的图（插件 ChoiceWindow 按「键名_yes.png / 键名_no.png」读），只收图片
        app.MapGet("/api/assets", () => Results.Json(new
        {
            bg = Scan("backgrounds", f => Media.IsMedia(f) && !Media.IsAudio(f)),
            audio = Scan("audio", Media.IsAudio),
            choices = Scan("choices", f => Media.IsMedia(f) && !Media.IsAudio(f) && !Media.IsVideo(f)),
        }));

        object[] Scan(string sub, Func<string, bool> keep)
        {
            var dir = ws.Resolve(sub);
            if (dir == null || !Directory.Exists(dir)) return Array.Empty<object>();
            return Directory.GetFiles(dir, "*", new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint }).Where(keep).Select(f => new FileInfo(f)).OrderBy(f => f.Name)
                .Select(object (f) => new { name = Path.GetRelativePath(dir, f.FullName).Replace('\\', '/'), size = f.Length, video = Media.IsVideo(f.Name) })
                .ToArray();
        }

        // 素材本体。<img>/<video> 的 src 没法带自定义头，所以令牌走查询串。
        // enableRangeProcessing 必须开——不支持 Range 请求，浏览器就不给你播 mp4。
        app.MapGet("/media", (string path, string t) =>
        {
            if (t != ws.Token) return Results.StatusCode(403);
            var full = ws.Resolve(path);
            if (full == null || !File.Exists(full) || !Media.IsMedia(full)) return Results.NotFound();
            return Results.File(full, Media.Mime(full), enableRangeProcessing: true);
        });

        app.MapGet("/api/dlg", (string path) =>
        {
            // 只读剧本（.dlg 和插件带的 .dlg.demo）：这个口子把文件原文吐给浏览器，不限后缀就是"读工作区任意文件"
            if (!path.EndsWith(".dlg", StringComparison.OrdinalIgnoreCase) && !path.EndsWith(".dlg.demo", StringComparison.OrdinalIgnoreCase))
                return Results.BadRequest(new { error = "bad_name", name = path });
            var full = ws.Resolve(path);
            if (full == null || !File.Exists(full)) return Results.NotFound(new { error = "文件不存在" });
            // stamp = 文件修改时间：存盘时带回来做乐观锁（quest/assort/bot 早就有，.dlg 一直裸奔，两个窗口互相盖）。
            // ⚠️ 必须是字符串：Ticks 是 64 位整数，JS 的 number 只有 53 位精度，当数字送出去再收回来永远对不上 → 每次存都 409
            var bytes = File.ReadAllBytes(full);
            return Results.Json(new { path, root = ws.Root, text = System.Text.Encoding.UTF8.GetString(bytes).TrimStart('\uFEFF'), stamp = FileStamp.Of(full, bytes) });
        });

        // 存盘：**收模型，不收文本**。文本一律由 DialogWriter 生成 ——
        // .dlg 只有一个写手，前端那份 toDlg() 已经退役（它会丢注释和好几个字段）。
        app.MapPost("/api/dlg", (string path, string? stamp, string? root, bool? force, DlgJson.Doc doc) =>
        {
            var full = ws.Resolve(path);
            if (full == null) return Results.BadRequest(new { error = "bad_path" });
            // 路径牢笼只管"别写出工作区"，管不了"别写坏工作区里别的文件"。
            // 这条闸门顺带也挡住了 `.dlg.demo`（插件带的示例，游戏根本不读它）——
            // 前端那句 confirm 只是提醒，真正的门必须在服务端，兄弟接口都是这么做的。
            if (!path.EndsWith(".dlg", StringComparison.OrdinalIgnoreCase))
                return Results.BadRequest(new { error = "bad_name", name = path });
            // 乐观锁：打开之后文件被别处改过（另一个窗口、/api/quests/link、记事本）就先问一句，别默默盖掉
            if ((root != null && FileStamp.Root(root) != FileStamp.Root(ws.Root)) ||
                (stamp != null && !FileStamp.SameRoot(stamp, full)))
                return Results.Json(new { error = "workspace_changed" }, statusCode: 409);
            // 右半边：打开后文件在盘上被改名 / 删掉。带旧 stamp 的保存先问一句；确认覆盖（force）就当新文件落盘——以前这一支不看 force，界面反复弹窗、永远存不回去（10-29）
            if (File.Exists(full) ? stamp == null || (force != true && Stamp(full) != stamp) : stamp != null && force != true)
                return Results.Json(new { error = "stale" }, statusCode: 409);
            // 正文守卫（见 DlgJson.BadTexts）：这种文件写得出、读回来就变形，拒写并点名
            var badText = DlgJson.BadTexts(DlgJson.ToTree(doc));
            if (badText.Count > 0) return Results.BadRequest(new { error = "bad_text", where = badText });
            // **原因必须说出来。** 这里以前是裸奔的：写手抛一次、或者目录被删了、文件只读、
            // 被别的程序占着，界面上只剩一个光秃秃的 "500"——作者看不懂，我们也无从查起
            // （日志提供者在 Program 里被清掉了，控制台连一行都不会有）。
            try
            {
                if (File.Exists(full) && DialogParser.Parse(File.ReadAllText(full), null).UnsafeToRewrite)
                    return Results.BadRequest(new { error = "unsafe_source" });
                var text = DialogWriter.Write(DlgJson.ToTree(doc));
                // 目录被删/改名过就补一个：打开时还在，存的时候没了，不该让作者丢掉这一次修改
                var dir = Path.GetDirectoryName(full);
                if (dir != null) Directory.CreateDirectory(dir);
                // 覆盖前先留一份 .bak：这是别人几十小时写的剧本，存错一次就毁了
                VisitAPI.Quests.TextFile.Write(full, text);
                return Results.Json(new { ok = true, bytes = text.Length, text, stamp = Stamp(full) });
            }
            catch (Exception e)
            {
                Console.WriteLine($"[dlg] 保存失败 / save failed: {path}" + Environment.NewLine + e);
                return Results.Text(Reason(e, path), "text/plain; charset=utf-8", statusCode: 500);
            }
        });

        // 只渲染不落盘：界面上"查看 .dlg"要看的就是这份将要写进文件的文本
        app.MapPost("/api/dlg/render", (DlgJson.Doc doc) =>
        {
            try { return Results.Json(new { text = DialogWriter.Write(DlgJson.ToTree(doc)) }); }
            catch (Exception e)
            {
                Console.WriteLine("[dlg] 渲染失败 / render failed:" + Environment.NewLine + e);
                return Results.Text(Reason(e, null), "text/plain; charset=utf-8", statusCode: 500);
            }
        });
    }

    /// <summary>把异常翻成作者看得懂的一句话。认不出来的照抄原文——总好过一个 500。</summary>
    static string Reason(Exception e, string? path) => e switch
    {
        UnauthorizedAccessException => $"没有写入权限（文件可能是只读的）/ no write permission (read-only?): {path}",
        DirectoryNotFoundException => $"目录不在了 / folder is gone: {path}",
        IOException => $"文件被占用或写入失败 / file is in use or the write failed: {path} — {e.Message}",
        _ => e.Message,
    };

    public record RootReq(string Path);
    public record PrefReq(string? Key, string? Value);
}
