using System.Diagnostics;
using System.Reflection;

namespace VisitAPI.Server;

public static class Program
{
    // 下面两个时刻由请求线程写、定时器线程读，所以都存成 long（UTC ticks）：
    // 64 位下 long 的读写是原子的，而 DateTime? 是 16 字节，撕裂读能读出"有值但时间是垃圾"的组合。

    /// 浏览器最后一次报到的时间。标签页被关掉后就不再报到，服务端据此自杀。
    static long _lastPing = DateTime.UtcNow.Ticks;

    /// 页面说"我要走了"的时刻（关标签页 / 关窗口 / 刷新都会发），0 表示没有待处理的告别。
    /// ⚠️ 不能收到就退（F5 刷新也会发这一发）：只记时刻，等 ByeGrace 宽限期，期间有新的 ping 进来（＝刚才是刷新）就撤销。
    static long _byeAt;
    static readonly TimeSpan ByeGrace = TimeSpan.FromSeconds(10);

    /// 还开着的 /live 长连接数量 —— 最可靠的那个信号：标签页一没 socket 就断，是操作系统告诉我们的，不用页面配合
    /// （定时报到会被浏览器掐到每分钟一次，pagehide 的告别不保证送到）。服务端每 20 秒写一个注释帧保活，页面被冻结也不影响连接本身。
    static int _clients;
    /// 连接数掉到 0 的时刻。0 表示"现在有人连着"。
    static long _zeroAt;
    /// 至少成功连上过一次。没有的话（浏览器太老 / EventSource 被拦）就只靠静默超时（Idle）。
    static bool _everLive;

    /// 多久没报到就认为页面没了。⚠️ 不能按「心跳间隔的几倍」拍：Chromium 系在标签页隐藏满 5 分钟后（intensive throttling）
    /// 把 setInterval 压到每分钟最多一次，设短了用户切走十几分钟服务端就自己退了、页面还开着。留 3 分钟，够扛三次被掐掉的心跳。
    static readonly TimeSpan Idle = TimeSpan.FromMinutes(3);

    /// 编辑器是 --no-browser 起的（测试 / 无头）：/api/data/open 不真开资源管理器。
    internal static bool NoBrowser { get; private set; }

    /// 入口（Run）：没接住的异常写进日志；不是 --no-browser 起的再弹一句（双击启动没有控制台，不弹就是一声不响地没了），退出码 1。
    public static void Main(string[] args)
    {
        try { Run(args); }
        catch (Exception e)
        {
            Log($"编辑器启动失败 / The editor failed to start:{Environment.NewLine}{e}");
            Environment.ExitCode = 1;
            if (!NoBrowser) Alert($"编辑器启动失败，原因已写进日志：{LogAt()}{Environment.NewLine}The editor failed to start; the reason is in the log: {LogAt()}");
        }
    }

    /// 弹一个系统提示框；弹不出来（没有桌面会话）就算了，日志里有。
    static void Alert(string text)
    {
        try { System.Windows.Forms.MessageBox.Show(text, "VisitAPI Editor", System.Windows.Forms.MessageBoxButtons.OK, System.Windows.Forms.MessageBoxIcon.Error); }
        catch { /* 没有桌面会话 */ }
    }

    /// 日志的完整路径（数据文件夹都定不下来时只说文件名）。
    static string LogAt() { try { return AppFolder.LogPath; } catch { return "visitapi-editor.log"; } }

    /// 启动：搬家（老版本 exe 旁的设置 / 日志 / 备份）→ 日志 → 备份根 → 三个根 → 挂路由 → 起服务 → 开页面 → 等退出。
    static void Run(string[] args)
    {
        // 下面所有提示都是中英双语，走 Log()：控制台一份（测试脚本从标准输出里读地址；双击启动的窗口模式没有控制台，就只剩下一份）、
        // 数据文件夹里的 visitapi-editor.log 一份（AppFolder；窗口模式看不到控制台，出问题从这儿查）。编码要最先设，
        // 不然前面那几条（备份根写不进去、--root 已不支持）在英文系统的控制台里是问号；窗口模式没有控制台，这一句会抛，吞掉
        try { Console.OutputEncoding = System.Text.Encoding.UTF8; } catch { /* 没有控制台 */ }
        NoBrowser = args.Contains("--no-browser");
        var moved = AppFolder.Adopt();      // 写日志之前先搬：exe 旁的老日志搬过去，LogStart 才会把它轮换成「上次的日志」
        LogStart();
        foreach (var line in moved) Log(line);
        var url = "http://127.0.0.1:0";
        CheckBackupRoot();
        var ws = OpenWorkspace(args);

        // 内容根 = exe 所在的文件夹（不认启动时的当前目录）；配置只要下面写的两项，默认的来源（appsettings*.json、ASPNETCORE_* 等环境变量、命令行）
        // 一概不读：它们的 Kestrel / urls 能把「只绑回环地址」盖掉。清掉之后挂一份空的内存配置，下面两项写进它（一个来源都没有时写了也存不住）
        var b = WebApplication.CreateBuilder(new WebApplicationOptions { ContentRootPath = AppContext.BaseDirectory });
        b.Configuration.Sources.Clear();
        b.Configuration.AddInMemoryCollection();
        b.Logging.ClearProviders();                 // ASP.NET 默认日志太吵，控制台留给我们自己说话
        // ⚠️ 只绑回环地址。绝不能绑 0.0.0.0——那等于把「随便读写你硬盘」开放给整个局域网。
        b.WebHost.UseUrls(url);
        // ⚠️ Host 头也要锁：默认 AllowedHosts=*，恶意网页把自己的域名 DNS 重绑到 127.0.0.1 后就成了同源，
        // 能读 <meta name="tok">，令牌那道闸就白设了。默认管线自带 HostFiltering 中间件，改这一项即可。
        b.Configuration["AllowedHosts"] = "127.0.0.1;localhost;[::1]";
        var app = b.Build();
        MapAll(app, ws);

        app.Start();
        url = app.Urls.Single();
        WatchBrowser(app.Lifetime);
        var (page, how, wv2) = OpenPage(args, url, ws, app.Lifetime);
        LogSummary(ws, page, how, wv2);
        app.WaitForShutdown();
    }

    /// 备份根 = 数据文件夹的 backups\（AppFolder.BackupsDir，见 Quests.Backups）。环境变量 VISITAPI_EDITOR_BACKUPS 设了就优先，是给测试脚本的：
    /// tests\_env.ps1 设一次，几十处启动行都不用改，备份全关进 FakeEFT。要最先设，后面读写配置时就会留备份。
    /// 备份根写不进去（数据文件夹没权限、环境变量指错）时每一次保存都会在备份那一步失败（Backups.Put：宁可不存也不丢上一版）——启动就试一次、吭一声
    static void CheckBackupRoot()
    {
        var bakRoot = Environment.GetEnvironmentVariable("VISITAPI_EDITOR_BACKUPS");
        Quests.Backups.Root = string.IsNullOrWhiteSpace(bakRoot) ? AppFolder.BackupsDir : Path.GetFullPath(bakRoot);
        try
        {
            Directory.CreateDirectory(Quests.Backups.Root);
            var probe = Path.Combine(Quests.Backups.Root, ".write-test");
            File.WriteAllBytes(probe, []);
            File.Delete(probe);
        }
        catch (Exception e) { Log($"⚠ 备份文件夹写不进去，保存会失败 / backup folder is not writable, saving will fail: {Quests.Backups.Root} — {e.Message}"); }
    }

    /// 两个库（任务库 / 内容库）各从哪来，见 PickQuestDb / PickModDb，剧本目录跟着任务库走；最后把老版本留下的 .bak 搬走。
    static Workspace OpenWorkspace(string[] args)
    {
        var ws = new Workspace();
        // ⚠️ 先读记忆再应用命令行：反过来的话，Set* 会先落一次盘，把文件里还没读到的行（比如 trader=）冲掉。
        ws.LoadRemembered();
        ws.FollowQuestDb();               // 记住的任务库定剧本目录，顺手认游戏根（下面扫候选要用）
        if (Arg(args, "--root=") is { } oldRoot)
            Log($"--root 已不支持，忽略（剧本目录跟着内容包走）/ --root is no longer supported, ignored (scripts live in the content pack): {oldRoot}");
        PickQuestDb(ws, Arg(args, "--quests="));
        PickModDb(ws, Arg(args, "--mods="));
        // 老版本留在模组文件夹里的 .bak 搬进备份文件夹（记住的目录不走 Set*，这里统一搬一次）
        BackupApi.Adopt(ws);
        return ws;
    }

    /// 任务库是独立的一条线：没装 VisitAPI 的人照样要能编任务。命令行 > 记住的 > 自动挑一个（已经有 quests 的；其中内容包 packs\* 优先）。
    /// 内容包优先：VisitAPI 5.0 只读 packs\<包>，可候选里同一模组的老布局 db\ 排在包前面 —— 不优先的话，留着老 db\quests 的机器
    /// 第一次打开就进了老 db，改的任务游戏里根本不加载。候选清单本身（/api/quests/roots）的顺序不动。
    static void PickQuestDb(Workspace ws, string? argQ)
    {
        if (argQ != null)
        {
            if (!ws.SetQuestDb(argQ))
                Log($"--quests 目录用不了，已忽略 / unusable folder, ignored: {argQ}");
        }
        else if (!ws.HasQuestDb)
        {
            var found = ws.ScanQuestRoots().Where(x => x.HasQuests).ToList();
            var pick = found.FirstOrDefault(x => Quests.QuestImages.IsPack(x.Path));
            if (pick.Path == null) pick = found.FirstOrDefault();
            if (pick.Path != null) ws.SetQuestDb(pick.Path);
        }
    }

    /// 内容库（BOT 外观 / 商人货架）也是独立一条线，理由见 Workspace.ModDb。命令行 > 记住的 > 自动探测：
    /// 只在恰好探测到一个时才自作主张：0 个或 2 个以上都交给界面让作者挑，替他猜错目录比让他点一下更烦人。
    static void PickModDb(Workspace ws, string? argM)
    {
        if (argM != null)
        {
            if (!ws.SetModDb(argM))
                Log($"--mods 目录用不了，已忽略 / unusable folder, ignored: {argM}");
        }
        else if (!ws.HasModDb)
        {
            var found = ws.ScanModRoots();
            if (found.Count == 1) ws.SetModDb(found[0].Path);
        }
    }

    /// 挂所有路由。⚠️ 顺序要紧：FileApi 带着两道闸门（排队、令牌），要最先挂。
    static void MapAll(WebApplication app, Workspace ws)
    {
        FileApi.Map(app, ws);
        ConvertApi.Map(app, ws);
        QuestApi.Map(app, ws);
        PackApi.Map(app, ws);
        HintApi.Map(app, ws);
        ModsApi.Map(app, ws);
        BotApi.Map(app, ws);
        AssortApi.Map(app, ws);
        BackupApi.Map(app, ws);
        ProjectApi.Map(app, ws);
        MapShell(app, ws);
    }

    /// 外壳：根地址、界面资源、报到、长连接（Live）、告别。
    static void MapShell(WebApplication app, Workspace ws)
    {
        // 根地址转到界面（next.html）
        app.MapGet("/", () => Results.Redirect("/ui/next.html"));
        // 界面（next.html + next.js / next.css / 各页 next-*.js、字体、图标），都是 wwwroot 里嵌进 exe 的资源。
        // 资源名是编译期固定的字符串，取不到就是 404，`..` 穿越不出去。
        app.MapGet("/ui/{name}", (string name) => Ui(name, ws));
        // 报到。顺手撤销待退出标记：能报到就说明刚才那声"我要走了"是刷新，不是关页面。
        app.MapGet("/api/ping", () =>
        {
            Volatile.Write(ref _lastPing, DateTime.UtcNow.Ticks);
            Volatile.Write(ref _byeAt, 0);
            return Results.Ok();
        });
        // 页面在不在，看这条长连接还通不通（见 _clients 上的注释）。
        // ⚠️ 挂在 /api 外面：EventSource 发不了自定义头，令牌只能走查询串，和 /media、/qimg 同一套。
        app.MapGet("/live", (HttpContext ctx, string? t) => Live(ctx, t, ws, app.Lifetime.ApplicationStopping));
        // 页面卸载时发这一发（关标签页/关窗口/刷新都会发）。真关还是刷新，交给宽限期去分辨。
        app.MapPost("/api/bye", () => { Volatile.Write(ref _byeAt, DateTime.UtcNow.Ticks); return Results.Ok(); });
    }

    /// /live 长连接：连上记一个，每 20 秒写一帧保活；页面断了或进程要退就出来、减一个（掉到 0 记下时刻，WatchBrowser 据此计时）。
    static async Task Live(HttpContext ctx, string? t, Workspace ws, CancellationToken stopping)
    {
        if (t != ws.Token) { ctx.Response.StatusCode = 403; return; }
        Interlocked.Increment(ref _clients);
        Volatile.Write(ref _zeroAt, 0);
        Volatile.Write(ref _byeAt, 0);          // 连上了就说明刚才那声告别是刷新
        Volatile.Write(ref _lastPing, DateTime.UtcNow.Ticks);
        _everLive = true;
        ctx.Response.Headers["Cache-Control"] = "no-store";
        ctx.Response.Headers["X-Accel-Buffering"] = "no";
        ctx.Response.ContentType = "text/event-stream";
        // 页面断了、或者进程要退（关窗口、心跳断）都要从这个循环里出来：只看 RequestAborted 的话，
        // 进程要退时长连接还挂着，要等 HostOptions.ShutdownTimeout（30 秒）才真退
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(ctx.RequestAborted, stopping);
        var tok = stop.Token;
        try
        {
            while (!tok.IsCancellationRequested)
            {
                // 冒号开头是 SSE 的注释帧，客户端不会当成消息，纯粹用来保活
                await ctx.Response.WriteAsync(": hi\n\n", tok);
                await ctx.Response.Body.FlushAsync(tok);
                await Task.Delay(TimeSpan.FromSeconds(20), tok);
            }
        }
        catch (OperationCanceledException) { /* 页面走了，正常路径 */ }
        finally
        {
            if (Interlocked.Decrement(ref _clients) == 0)
                Volatile.Write(ref _zeroAt, DateTime.UtcNow.Ticks);
        }
    }

    /// 开界面（/ui/next.html）：默认 exe 自己开窗口（EditorWindow，WebView2）；--browser 交给系统浏览器（没有 WebView2 运行时也走这条）；
    /// --no-browser 什么都不开（自动化测试要用，不然弹出的页面会一直替它报到、心跳超时测不出来；远程 / 无头跑也用得上）。
    /// 回：页面地址、怎么开的（window / browser / none）、WebView2 运行时的版本（没装是 null）。
    static (string Page, string How, string? Wv2) OpenPage(string[] args, string url, Workspace ws, IHostApplicationLifetime life)
    {
        var page = url.TrimEnd('/') + "/ui/next.html";
        var wv2 = EditorWindow.RuntimeVersion();
        var how = args.Contains("--no-browser") ? "none" : args.Contains("--browser") || wv2 == null ? "browser" : "window";
        if (how == "window")
        {
            EditorWindow.Open(page, ws, Log, life.StopApplication, OpenBrowser);
            life.ApplicationStopping.Register(EditorWindow.Close);   // 心跳断：窗口跟着收
        }
        else if (how == "browser") OpenBrowser(page);
        return (page, how, wv2);
    }

    /// 启动后的几行交代：地址、怎么开的、三个根、数据文件夹和备份在哪、怎么退出。
    static void LogSummary(Workspace ws, string page, string how, string? wv2)
    {
        // 中英双语：界面的语言开关在页面里，这里还没连上页面，拿不到那个偏好，只能两种都印。
        Log($"VisitAPI Editor  [{BuildStamp()}]  →  {page}");
        Log(how == "window" ? $"窗口 / Window    : WebView2 {wv2}" : how == "none" ? "不开页面 / No page opened : --no-browser"
            : wv2 == null ? "没找到 WebView2 运行时，改用浏览器 / WebView2 runtime not found, using the browser" : "浏览器 / Browser   : --browser");
        Log(ws.HasRoot
            ? $"工作区 / Workspace : {ws.Root}"
            : "工作区未设置：先在任务页选一个内容包（packs\\ 下的文件夹）/ Workspace not set — pick a content pack (a folder under packs\\) on the Quests page.");
        // 找不到任务库不是"缺了 VisitAPI"——任务编辑和 VisitAPI 解绑，
        // 界面会把这台机器上能放任务的地方列出来让人挑，所以这里别报某个具体路径。
        Log(ws.HasQuestDb
            ? $"任务库 / Quests    : {ws.QuestDb}"
            : "没找到任务库，界面里会让你挑一个 / Quest DB not found — the page will let you pick one.");
        Log(ws.HasModDb
            ? $"内容库 / Content   : {ws.ModDb}"
            : "没定内容库（BOT 外观 / 商人货架），界面里会让你挑 / Content folder not set — the page will let you pick.");
        Log($"数据 / Data        : {AppFolder.Dir}");
        Log($"备份 / Backups     : {Quests.Backups.Root}");
        Log(how == "window" ? "关掉窗口就退出。/ Closing the window shuts this down." : "关掉浏览器标签页会自动退出。/ Closing the browser tab shuts this down.");
    }

    /// 控制台 + 数据文件夹里的 visitapi-editor.log（AppFolder.LogPath）各一份。文件每次启动清空只留这一次：它是给"打不开 / 一开就没了"查原因用的，不是流水账。
    /// 清空之前先把上一次的那份留成 visitapi-editor.prev.log（只留一份）：作者重启一次再来报问题，上一次的栈还在。
    /// 写不进去（数据文件夹建不出来、没权限）就只剩控制台，不算错。接口出错时的栈也记这里（FileApi.Fail、SaveSteps.Commit），所以是 internal。
    static readonly object LogLock = new();
    static void LogStart()
    {
        try { Directory.CreateDirectory(AppFolder.Dir); } catch { /* 建不出来就只剩控制台 */ }
        try { if (File.Exists(AppFolder.LogPath)) File.Copy(AppFolder.LogPath, AppFolder.PrevLogPath, true); } catch { /* 留不下上一份不耽误这一次 */ }
        try { File.WriteAllText(AppFolder.LogPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] VisitAPI Editor {BuildStamp()}{Environment.NewLine}"); } catch { }
    }
    internal static void Log(string s)
    {
        Console.WriteLine(s);
        try { lock (LogLock) File.AppendAllText(AppFolder.LogPath, s + Environment.NewLine); } catch { /* 只剩控制台 */ }
    }

    /// 命令行里 `--root=…` 这种参数的值（第一个以 prefix 开头的那个，去掉前缀）；没写回 null。
    static string? Arg(string[] args, string prefix) => args.FirstOrDefault(a => a.StartsWith(prefix))?[prefix.Length..];

    /// 版本 + 构建时间，形如 1.4.0+b261210-0326（UTC）：一眼看出跑的是不是旧 exe。
    /// ⚠️ 值来自编译期写进程序集的 InformationalVersion，不是文件修改时间 —— 后者在用户从 Release 下载后会变成下载时间，显示出来是假的。
    public static string BuildStamp() =>
        Assembly.GetExecutingAssembly()
            .GetCustomAttribute<System.Reflection.AssemblyInformationalVersionAttribute>()
            ?.InformationalVersion ?? "?";

    /// 界面整包嵌在 exe 里（见 csproj），按逻辑名取出来直接返回。
    /// 页面里塞一个 <meta name="tok"> 把本次运行的令牌带过去——这是前端唯一的令牌来源。
    /// 偏好也在这儿整包注进 window.PREFS：端口随机挑导致 localStorage 每次启动都是新的，
    /// 只有服务端下发才能让语言/主题在脚本第一行就拿到、不闪一下错误的样子。
    /// （JsonSerializer 默认把 < 转义成 <，注进 script 块不会被内容截断。）
    static IResult Ui(string name, Workspace ws)
    {
        var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("ui/" + name);
        if (s == null) return Results.NotFound(VisitAPI.Compiler.Lang.L($"界面资源缺失: {name}", $"UI resource missing: {name}"));
        if (!name.EndsWith(".html")) return Results.Stream(s, Mime(name));
        using var r = new StreamReader(s);
        var prefs = ws.PrefsJson();   // 拿偏好的锁：/ui/* 不在排队锁里
        var html = r.ReadToEnd().Replace("<!--TOKEN-->",
            $"<meta name=\"tok\" content=\"{ws.Token}\">\n<script>window.PREFS={prefs}</script>");
        return Results.Content(html, Mime(name));
    }

    static string Mime(string name) => Path.GetExtension(name).ToLowerInvariant() switch
    {
        ".html" => "text/html; charset=utf-8",
        ".js" => "text/javascript; charset=utf-8",
        ".css" => "text/css; charset=utf-8",
        ".png" => "image/png",
        ".ico" => "image/x-icon",
        ".jpg" or ".jpeg" => "image/jpeg",
        ".mp4" => "video/mp4",
        // 新界面（src\VisitAPI.Web）的字体随 exe 带，不联网
        ".woff2" => "font/woff2",
        _ => "application/octet-stream",
    };

    /// 没人看着就别占着进程：有 /live 长连接就不退；长连接掉到 0、或页面告别（/api/bye）后过了 ByeGrace 宽限期（分辨关闭和 F5 刷新）就退；
    /// 从没连上过长连接的，靠 Idle 静默超时兜底（定得很宽，见 Idle 上的注释）。
    static void WatchBrowser(IHostApplicationLifetime life)
    {
        var t = new System.Threading.Timer(_ =>
        {
            // 各读一次存进局部变量：读两遍的话，中间来一发 ping 就能读出自相矛盾的组合
            var now = DateTime.UtcNow.Ticks;
            if (Volatile.Read(ref _clients) > 0) return;      // 有连接＝页面确实还开着，别的信号都不用看

            var zeroAt = Volatile.Read(ref _zeroAt);
            var byeAt = Volatile.Read(ref _byeAt);
            // 长连接断了，或者页面说了声"我要走了"——两条都只是开始计时，宽限期是为了分辨 F5
            var closed = (zeroAt != 0 && now - zeroAt > ByeGrace.Ticks)
                      || (byeAt != 0 && now - byeAt > ByeGrace.Ticks);
            // 从来没连上过长连接（浏览器不支持 / 被拦），那就只能靠静默超时
            var silent = !_everLive && now - Volatile.Read(ref _lastPing) > Idle.Ticks;
            if (!closed && !silent) return;
            Log(closed ? "页面已关闭，退出。/ Page closed, shutting down."
                       : "页面长时间没有响应，退出。/ Page went silent, shutting down.");
            life.StopApplication();
        }, null, TimeSpan.FromSeconds(15), TimeSpan.FromSeconds(3));
        life.ApplicationStopping.Register(() => t.Dispose());
    }

    /// UseShellExecute 才会交给系统去开默认浏览器；开不起来不算致命，打印地址让用户自己贴。
    static void OpenBrowser(string url)
    {
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
        catch (Exception e) { Log($"没能自动打开浏览器（{e.Message}），请手动访问上面的地址。/ Could not open the browser, open the address above by hand."); }
    }
}
