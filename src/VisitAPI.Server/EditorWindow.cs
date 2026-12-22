using System.Drawing;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace VisitAPI.Server;

/// 编辑器自己的窗口：exe 在自己的 STA 线程上开 WinForms 窗口装 WebView2（浏览器标签页会被关错、挤掉、心跳被后台节流；窗口关了就是关了，当场退出）。
/// 没有系统标题栏：WM_NCCALCSIZE 把标题栏划进客户区，页面顶栏 app-region: drag 当标题栏，三颗钮画在页面里（chrome.webview.postMessage 过来）；
/// 上边框被 WebView2 盖着、系统摸不到，页面顶边那条透明区域按下发 {cmd:"resize"}，这边交给系统拉大小。外链只把 http / https 交给系统浏览器；
/// 关窗前问页面有没有没保存的改动、编译在跑就等它编完；位置大小记偏好 pref.win；没有 WebView2 运行时就退回浏览器。
/// ⚠️ WebView2 的用户数据放 %LocalAppData%\VisitAPI Editor\WebView2：默认会建在 exe 旁边（<exe>.WebView2），那是游戏根目录，不能往里扔缓存。
static class EditorWindow
{
    static Shell? _form;

    /// WebView2 运行时的版本；没装返回 null。
    public static string? RuntimeVersion()
    {
        try { return CoreWebView2Environment.GetAvailableBrowserVersionString(); }
        catch { return null; }
    }

    /// 在自己的线程上开窗口。窗口被用户关掉时调 onClosed（服务端据此退出）；
    /// 窗口开不起来（WebView2 初始化失败）时改用 openBrowser，这时不调 onClosed——页面在浏览器里，退出交给心跳。
    public static void Open(string url, Workspace ws, Action<string> log, Action onClosed, Action<string> openBrowser)
    {
        var t = new Thread(() =>
        {
            var shown = false;
            try
            {
                System.Windows.Forms.Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
                System.Windows.Forms.Application.EnableVisualStyles();
                System.Windows.Forms.Application.SetCompatibleTextRenderingDefault(false);
                /* ⚠️ 窗口过程 / 事件里抛的异常交给 ThreadException：写进日志，窗口照常开着。别改成 ThrowException 指望抛到下面的 catch：
                   异常穿不过原生回调，进程当场崩（0xC000041D），日志里什么也没有。CatchException 不挂处理会弹 WinForms 自己的错误框把线程卡住，所以两行一起 */
                System.Windows.Forms.Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                System.Windows.Forms.Application.ThreadException += (_, e) =>
                    log($"窗口线程出错（记下了，窗口照常开着）/ window thread error (logged, the window stays): {e.Exception}");
                using var f = new Shell(url, ws, log, openBrowser);
                _form = f;
                shown = true;
                System.Windows.Forms.Application.Run(f);
                if (f.FellBack) return;
            }
            catch (Exception e)
            {
                log($"窗口出错，退回浏览器 / window failed, falling back to the browser: {e.Message}");
                if (!shown) { openBrowser(url); return; }
            }
            finally { _form = null; }
            onClosed();
        });
        t.SetApartmentState(ApartmentState.STA);
        t.Name = "editor-window";
        t.Start();
    }

    /// 服务端要退了（心跳断）：窗口也收掉，不再问。
    public static void Close()
    {
        var f = _form;
        if (f == null || f.IsDisposed) return;
        try { f.BeginInvoke(f.ForceClose); } catch { /* 窗口已经在关了 */ }
    }

    /// 「从 4.1.6 导入」的选文件窗口：系统自己的「打开」窗口，筛 *.dlg、单选，起始目录 start（null / 不在了 = 系统自己定）。
    /// WinForms 的窗口只能在建它的线程上碰，所以交给窗口线程去弹（BeginInvoke），这边等它关掉。
    /// 回：选中的完整路径；取消了 = ""；没有窗口（--no-browser / --browser / WebView2 没起来退回了浏览器 / 窗口正在关）= null。
    public static Task<string?> PickDlg(string? start)
    {
        var f = _form;
        if (f == null || f.IsDisposed || !f.IsHandleCreated) return Task.FromResult<string?>(null);
        var done = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        try
        {
            f.BeginInvoke(() =>
            {
                try { done.TrySetResult(f.PickFile(start)); }
                catch (Exception e) { done.TrySetException(e); }
            });
        }
        catch (Exception e) when (e is InvalidOperationException or ObjectDisposedException) { return Task.FromResult<string?>(null); }   // 窗口正在关
        return done.Task;
    }

    /// ⚠️ 切输入语言（中文键盘 ⇄ 英文键盘）的两条消息直接交给系统默认处理、不经 WinForms：WinForms 会拿系统语言号（中文 2052）造 CultureInfo 发事件，
    /// 编辑器是 InvariantGlobalization，造不出来就抛（CultureNotFoundException，栈在 WmInputLangChange），抛在窗口过程里进程当场崩。
    /// 那两个事件编辑器不用（输入法照样切换，WM_INPUTLANGCHANGE 照样传给子窗口）；窗口和网页控件都要拦。
    static bool IsInputLang(int msg) => msg is 0x0050 or 0x0051;   // WM_INPUTLANGCHANGEREQUEST / WM_INPUTLANGCHANGE

    /// WebView2 控件本身也是 WinForms 控件，切输入语言的消息也会走它的 WmInputLangChange（崩的那一下就是在它身上）。
    sealed class Web : WebView2
    {
        protected override void WndProc(ref Message m)
        {
            if (IsInputLang(m.Msg)) { DefWndProc(ref m); return; }
            base.WndProc(ref m);
        }
    }

    sealed class Shell : Form
    {
        const int WM_NCCALCSIZE = 0x0083, WM_NCLBUTTONDOWN = 0x00A1;
        const int HTTOP = 12, HTTOPLEFT = 13, HTTOPRIGHT = 14;
        const int SM_CYSIZEFRAME = 33, SM_CXPADDEDBORDER = 92;
        [StructLayout(LayoutKind.Sequential)] struct RECT { public int left, top, right, bottom; }
        [StructLayout(LayoutKind.Sequential)] struct NCCALCSIZE_PARAMS { public RECT rgrc0, rgrc1, rgrc2; public IntPtr lppos; }
        [DllImport("user32.dll")] static extern int GetSystemMetricsForDpi(int nIndex, uint dpi);
        [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr hwnd);
        [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr hwnd);
        [DllImport("user32.dll")] static extern bool ReleaseCapture();
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam);

        readonly WebView2 _web = new Web();
        readonly Workspace _ws;
        readonly Action<string> _log, _browser;
        readonly string _url;
        bool _force;
        /// WebView2 没起来、页面改开在浏览器里：窗口关掉不算"用户关了编辑器"。
        public bool FellBack { get; private set; }

        public Shell(string url, Workspace ws, Action<string> log, Action<string> browser)
        {
            _url = url; _ws = ws; _log = log; _browser = browser;
            Text = "VisitAPI Editor";
            try { Icon = Icon.ExtractAssociatedIcon(Environment.ProcessPath ?? ""); } catch { /* 没图标就没图标 */ }
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Color.FromArgb(0x82, 0x91, 0xb8);   // 垫子的颜色：页面来之前的那一瞬
            MinimumSize = new Size(1100, 700);
            Place();
            _web.Dock = DockStyle.Fill;
            _web.DefaultBackgroundColor = BackColor;        // 第一帧不闪白
            Controls.Add(_web);
            Load += async (_, _) => await Boot();
            Shown += (_, _) => _log($"窗口已打开 / window shown : {Bounds.Width}×{Bounds.Height} @ {Bounds.X},{Bounds.Y}{(WindowState == FormWindowState.Maximized ? " (max)" : "")}");
            Resize += (_, _) => PostState();
            FormClosing += OnClosing;
        }

        /// 系统边框的厚度：最大化时窗口比屏幕大这么多，客户区要从这儿起，不然顶上一条被切到屏幕外。
        static int FrameY(IntPtr hwnd) { var dpi = GetDpiForWindow(hwnd); return GetSystemMetricsForDpi(SM_CYSIZEFRAME, dpi) + GetSystemMetricsForDpi(SM_CXPADDEDBORDER, dpi); }

        /// WM_NCCALCSIZE 把标题栏划进客户区（左右下的边框照旧留给系统，大小还是它调、阴影还是它画）。
        /// ⚠️ 句柄一律用消息自带的 m.HWnd：第一条 WM_NCCALCSIZE 在 CreateWindow 里就来了，那时 this.Handle 还没挂上，读它会再进一次创建、当场抛；
        /// 最大化也查 IsZoomed，不看 WindowState——切到最大化时这条消息先于 WM_SIZE，缓存的状态还是旧的。
        protected override void WndProc(ref Message m)
        {
            if (IsInputLang(m.Msg)) { DefWndProc(ref m); return; }   // 切输入语言：见 IsInputLang
            if (m.Msg == WM_NCCALCSIZE && m.WParam != IntPtr.Zero)
            {
                var p = Marshal.PtrToStructure<NCCALCSIZE_PARAMS>(m.LParam);
                var top = p.rgrc0.top;
                base.WndProc(ref m);                        // 系统先算：扣掉边框和标题栏
                p = Marshal.PtrToStructure<NCCALCSIZE_PARAMS>(m.LParam);
                p.rgrc0.top = top + (IsZoomed(m.HWnd) ? FrameY(m.HWnd) : 0);   // 再把标题栏那一段要回来
                Marshal.StructureToPtr(p, m.LParam, false);
                m.Result = IntPtr.Zero;
                return;
            }
            base.WndProc(ref m);
        }

        /// 页面顶边那条透明区域按下了：让系统从上边（或上角）开始拉大小，鼠标还按着，它自己接着跟。
        void StartResize(string edge)
        {
            if (WindowState != FormWindowState.Normal) return;
            var ht = edge == "tl" ? HTTOPLEFT : edge == "tr" ? HTTOPRIGHT : HTTOP;
            ReleaseCapture();
            SendMessage(Handle, WM_NCLBUTTONDOWN, ht, IntPtr.Zero);
        }

        /// 上次的位置和大小（还在某块屏幕上才用），否则主屏居中、1600×960 以内。
        void Place()
        {
            var wa = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1600, 960);
            if (_ws.Pref("win") is { } s)   // 拿偏好的锁读（窗口线程，不在请求的排队锁里）
            {
                var p = s.Split(',');
                if (p.Length == 5 && int.TryParse(p[0], out var x) && int.TryParse(p[1], out var y) && int.TryParse(p[2], out var w) && int.TryParse(p[3], out var h)
                    && w >= MinimumSize.Width && h >= MinimumSize.Height)
                {
                    var r = new Rectangle(x, y, w, h);
                    if (Screen.AllScreens.Any(sc => sc.WorkingArea.IntersectsWith(r)))
                    {
                        StartPosition = FormStartPosition.Manual;
                        Bounds = r;
                        if (p[4] == "1") WindowState = FormWindowState.Maximized;
                        return;
                    }
                }
            }
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(Math.Max(MinimumSize.Width, Math.Min(1600, wa.Width - 80)), Math.Max(MinimumSize.Height, Math.Min(960, wa.Height - 80)));
        }

        async Task Boot()
        {
            try
            {
                var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VisitAPI Editor", "WebView2");
                var env = await CoreWebView2Environment.CreateAsync(null, dir);
                await _web.EnsureCoreWebView2Async(env);
                var c = _web.CoreWebView2;
                c.Settings.IsStatusBarEnabled = false;
                c.Settings.IsNonClientRegionSupportEnabled = true;   // 页面顶栏的 app-region: drag 就是标题栏
                c.NewWindowRequested += (_, e) => { e.Handled = true; OpenOut(e.Uri); };    // 外链去系统浏览器，别在这儿再开一层
                c.NavigationStarting += (_, e) => { if (!WebLinks.Own(e.Uri, _url)) { e.Cancel = true; OpenOut(e.Uri); } };   // 窗口里只走编辑器自己的页面
                c.WindowCloseRequested += (_, _) => Close();
                c.DocumentTitleChanged += (_, _) => { var t = c.DocumentTitle; Text = string.IsNullOrWhiteSpace(t) ? "VisitAPI Editor" : t; };
                c.WebMessageReceived += (_, e) => OnMessage(e.WebMessageAsJson);
                c.NavigationCompleted += (_, _) => PostState();
                _log($"WebView2 就绪 / ready : {env.BrowserVersionString}, {dir}");
                c.Navigate(_url);
            }
            catch (Exception e)
            {
                FellBack = true;
                _log($"WebView2 没起来，退回浏览器 / WebView2 did not start, falling back to the browser: {e.Message}");
                _browser(_url);
                Close();
            }
        }

        /// 站外的链接交给系统浏览器：只放 http / https（WebLinks.Outside），别的一律不开，日志里记一句。
        void OpenOut(string uri)
        {
            if (WebLinks.Outside(uri)) _browser(uri);
            else _log($"没打开：只开 http / https 的链接 / not opened, only http / https links are: {uri}");
        }

        /// 页面来的话：{cmd:"min"|"max"|"close"} 三颗钮；{cmd:"resize", edge:"top"|"tl"|"tr"} 顶边按下了。
        void OnMessage(string json)
        {
            try
            {
                using var d = JsonDocument.Parse(json);
                if (d.RootElement.ValueKind != JsonValueKind.Object || !d.RootElement.TryGetProperty("cmd", out var cmd)) return;
                switch (cmd.GetString())
                {
                    case "min": WindowState = FormWindowState.Minimized; break;
                    case "max": WindowState = WindowState == FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized; break;
                    case "close": Close(); break;
                    case "resize": StartResize(d.RootElement.TryGetProperty("edge", out var e) ? e.GetString() ?? "top" : "top"); break;
                }
            }
            catch { /* 听不懂的不理 */ }
        }

        /// 告诉页面现在是不是最大化（它换 ☐ / ❐ 那颗钮的样子）。
        void PostState()
        {
            var c = _web.CoreWebView2; if (c == null) return;
            try { c.PostWebMessageAsJson(JsonSerializer.Serialize(new { maximized = WindowState == FormWindowState.Maximized })); } catch { /* 页面还没在 */ }
        }

        /// 关窗口前问一声页面：有没有没保存的改动（window.__vapiDirty）；编译在跑、或有补编在排队（window.__vapiBusy）就先不关、等它编完（WaitBuild）
        /// —— 不等的话「编译中再存一次、存完马上关窗」那次改动进了盘却没编进内容包。不脏不忙当场关。
        async void OnClosing(object? sender, FormClosingEventArgs e)
        {
            if (_force || FellBack || _web.CoreWebView2 == null) { Remember(); return; }
            e.Cancel = true;
            if (_closing) return;   // 上一次关闭还在问 / 还在等编译跑完：再点关闭不重复弹框，也不叠第二个等待
            _closing = true;
            try
            {
                var discard = await Ask("__vapiDirty");
                if (discard && !ConfirmDiscard()) return;
                if (await Ask("__vapiBusy") && !await WaitBuild(discard)) return;
            }
            finally { _closing = false; }
            ForceClose();
        }

        /// 页面上的一个判断（window.__vapiDirty / __vapiBusy）：真 / 假。页面没在、没挂这个函数，当假。
        async Task<bool> Ask(string fn)
        {
            try { return (await _web.CoreWebView2.ExecuteScriptAsync($"typeof window.{fn}==='function'&&window.{fn}()?'1':'0'")).Contains('1'); }
            catch { return false; }
        }

        bool ConfirmDiscard() => MessageBox.Show(this,
            "有改动还没保存，关掉就丢了。\nThere are unsaved changes; closing loses them.\n\n确定关闭？ / Close anyway?",
            "VisitAPI Editor", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes;

        /// 一次关闭正在走（问页面、弹「有改动没保存」、等编译跑完）：这时再点关闭不重复弹框、不叠第二个等待。
        bool _closing;

        /// 等编译（和排着的补编）跑完再关：页面上说一句「还在编译，编完自动关」（Note，只说一次；窗口没有系统标题栏，改标题看不见），
        /// 每 200 ms 问一次，变假就关；最多等 60 秒，超时照关、记一行日志。编完先收掉那句；关之前作者本来不脏、等的时候又改了东西，再问一次要不要丢
        /// （不问就关会把它悄悄丢掉；选了不关，那句「编完自动关」也不能还挂着）。discarded = 等之前已经问过、作者点了「确定关闭」：不再问第二遍。
        /// 回 false = 作者不关了。
        async Task<bool> WaitBuild(bool discarded)
        {
            await Note(true);
            var until = DateTime.UtcNow.AddSeconds(60);
            while (await Ask("__vapiBusy"))
            {
                if (DateTime.UtcNow > until) { _log("关窗时编译等了 60 秒还没跑完，照关 / closing: the build was still running after 60 s, closing anyway"); return true; }
                await Task.Delay(200);
            }
            await Note(false);
            return discarded || !await Ask("__vapiDirty") || ConfirmDiscard();
        }

        /// 页面上那句「还在编译，编完自动关」挂上 / 收掉（window.__vapiClosing，App.svelte）。页面没在就算了。
        async Task Note(bool on)
        {
            try { await _web.CoreWebView2.ExecuteScriptAsync($"typeof window.__vapiClosing==='function'&&window.__vapiClosing({(on ? "true" : "false")})"); }
            catch { /* 页面没在 */ }
        }

        public void ForceClose() { _force = true; Close(); }

        /// 在窗口线程上弹「打开」窗口（PickDlg）：挂在编辑器窗口上（模态，盖在它上面、它点不动）。
        /// RestoreDirectory：窗口关掉后把进程的当前目录放回去 —— 系统的打开窗口会改它，编辑器有的地方拿相对路径拼。
        public string PickFile(string? start)
        {
            using var d = new OpenFileDialog
            {
                Title = "从 4.1.6 导入剧本 / Import a 4.1.6 script",
                Filter = "4.1.6 剧本 / 4.1.6 script (*.dlg)|*.dlg",
                Multiselect = false,
                CheckFileExists = true,
                RestoreDirectory = true,
            };
            if (start != null && Directory.Exists(start)) d.InitialDirectory = start;
            return d.ShowDialog(this) == DialogResult.OK ? d.FileName : "";
        }

        void Remember()
        {
            var r = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
            _ws.SetPref("win", $"{r.X},{r.Y},{r.Width},{r.Height},{(WindowState == FormWindowState.Maximized ? 1 : 0)}");
        }
    }
}
