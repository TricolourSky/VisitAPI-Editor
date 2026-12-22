using System.Globalization;
using VisitAPI.Quests;
using VisitAPI.Script;

namespace VisitAPI.Server;

/// 「4.1.6 剧本一键转成 5.0」的接口；转换本身在 ScriptConvert（链 VisitAPI 5.0 的 tools\DlgConvert）。
/// GET /api/dlg 碰到 4.1.6 剧本时给转换后的预览（FileApi 调 InWorkspace）；POST /api/dlg/convert 就地转（原件进备份，还原页整捆换回）；
/// GET / POST /api/dlg/import 预览 / 导入工作区外的一份（素材一起拷进内容包，只新增不覆盖）；POST /api/pick 弹选文件窗口。写的两个都带 stamp 做乐观锁；只转剧本，任务 / 章节 / 文案不搬。
public static class ConvertApi
{
    /// 选文件窗口的起始目录记在偏好里：上次选的那个文件夹（Workspace.SetPref 的键）。
    const string ImportDir = "import.dir";
    /// 4.1.6 原件另存的文件夹名：转换换掉一份 4.1.6 剧本时，原件原样另存进编辑器备份文件夹下的 4.1.6原件\<包名>\（KeepDirOf），
    /// 不进包、不参与备份轮换，永久留着备查。
    internal const string KeepDir = "4.1.6原件";
    /// 选文件窗口开着（1）：不进排队锁，同时再来一个就回 pick_busy，别叠两个窗口。
    static int _picking;

    public static void Map(WebApplication app, Workspace ws)
    {
        app.MapPost("/api/dlg/convert", (string? path, string? stamp, string? root) =>
            Guard("[convert] 转换失败 / convert failed: " + path, path, () => InPlace(ws, path ?? "", stamp, root)));
        app.MapGet("/api/dlg/import", (string? file) =>
            Guard("[convert] 导入预览失败 / import preview failed: " + file, file, () => Peek(ws, file)));
        app.MapPost("/api/dlg/import", (string? file, string? stamp, bool? overwrite) =>
            Guard("[convert] 导入失败 / import failed: " + file, file, () => Import(ws, file, stamp, overwrite == true)));
        app.MapPost("/api/pick", () => Pick(ws));
    }

    /// 出错（读不动、写不进、转换器自己抛了）：栈记进日志，回 500 + 作者看得懂的原因（同存盘，FileApi.Fail）。
    static IResult Guard(string what, string? path, Func<IResult> body)
    {
        try { return body(); }
        catch (Exception e) { return FileApi.Fail(what, e, path); }
    }

    static IResult Conflict(string error) => Results.Json(new { error }, statusCode: 409);

    /// GET /api/dlg 碰到 4.1.6 写法的 .dlg（FileApi 调）：回包和 5.0 的一样（path / root / text / stamp / doc），只是 doc 换成转换后的预览
    /// （doc.old 仍是 true，存盘会拒；不能转时是空模型），另带 convert（Report）。
    internal static IResult InWorkspace(Workspace ws, string full, string path, string text, string stamp) =>
        Guard("[convert] 转换预览失败 / convert preview failed: " + path, path, () =>
        {
            var r = ScriptConvert.FromFile(full, QuestFiles(ws));
            return Results.Json(new { path, root = ws.Root, text, stamp, doc = ScriptConvert.Preview(r) ?? new SDoc { Old = true }, convert = Report(r, full) });
        });

    /// 转换报告（网页横幅用）。target = 转完写到哪个 .dlg（就地转换就是它自己，导入是工作区里同名的那个）。
    /// ok 能转；errors 5.0 做不到的写法（有就不能转）；warnings 认不出、原样留成注释 / 丢掉的写法；nodes / lines / triggers / langs 统计；
    /// files 会写出的文件；moved 现役有、新剧本没有的语言（转的时候挪进备份）；questFiles / questWarn 任务 id 换任务名用的任务文件；dlg 转出来的 .dlg 原文。
    static object Report(ScriptConvert.Result r, string target) => new
    {
        ok = r.Ok,
        errors = r.Errors,
        warnings = r.Warnings,
        nodes = r.Nodes,
        lines = r.Lines,
        triggers = r.Triggers,
        langs = r.Langs,
        files = Files(r),
        moved = ScriptFiles.Locs(target).Where(x => !r.Langs.Contains(x.Lang, StringComparer.OrdinalIgnoreCase)).Select(x => Path.GetFileName(x.Path)).ToList(),
        questFiles = r.QuestFiles,
        questWarn = r.QuestWarn,
        dlg = r.Dlg,
    };

    /// 转完写出的文件名：剧本本身 + 每种译文一份。
    static List<string> Files(ScriptConvert.Result r) => [r.Stem + ".dlg", .. r.Langs.Select(l => $"{r.Stem}.{l}.loc")];

    /// 任务 id 换任务名用的任务文件：当前任务库的 quests\*.json，跳过编译器编出来的启动器（ScriptBuild.IsStarter），按文件名 Ordinal 排好一份一份读；
    /// 没有任务库 = 一份都没有，任务 id 原样留着。
    static List<string> QuestFiles(Workspace ws)
    {
        var dir = ws.HasQuestDb ? Path.Combine(ws.QuestDb, "quests") : null;
        if (dir == null || !Directory.Exists(dir)) return [];
        return Directory.GetFiles(dir, "*.json").Where(f => f.EndsWith(".json", StringComparison.OrdinalIgnoreCase) && !ScriptBuild.IsStarter(f))
            .OrderBy(Path.GetFileName, StringComparer.Ordinal).ToList();
    }

    /// 不能转：不是 4.1.6 的写法（not_old），或者有 5.0 做不到的写法（cannot_convert + errors）。一个文件都不写。
    static IResult? Refuse(ScriptConvert.Result r) =>
        !r.Old ? Results.BadRequest(new { error = "not_old" })
        : !r.Ok ? Results.BadRequest(new { error = "cannot_convert", errors = r.Errors })
        : null;

    /// POST /api/dlg/convert?path=…&stamp=…[&root=…]：工作区里那份 4.1.6 剧本就地转。乐观锁同存盘（stamp = 打开时 GET /api/dlg 给的那个）：
    /// 换过工作区 → 409 workspace_changed；没带 stamp、打开后文件（连同旁边的 .loc）被改过 → 409 stale；
    /// 原件另存的文件夹被一个同名文件挡着、原件没地方另存 → 409 keep_blocked。
    /// 成功回 ok / path / stamp（转完的新指纹）/ files（写了哪些）/ moved（挪进备份的旧 .loc）/ kept（原件另存在哪，完整路径）。
    static IResult InPlace(Workspace ws, string path, string? stamp, string? root)
    {
        if (!path.EndsWith(".dlg", StringComparison.OrdinalIgnoreCase)) return Results.BadRequest(new { error = "bad_name", name = path });
        var full = ws.Resolve(path);
        if (full == null) return Results.BadRequest(new { error = "bad_path" });
        if (!File.Exists(full)) return Results.NotFound(new { error = "not_found", name = path });
        if ((root != null && FileStamp.Root(root) != FileStamp.Root(ws.Root)) || (stamp != null && !FileStamp.SameRoot(stamp, full)))
            return Conflict("workspace_changed");
        if (stamp == null || FileApi.Stamp(full) != stamp) return Conflict("stale");
        var r = ScriptConvert.FromFile(full, QuestFiles(ws));
        if (Refuse(r) is { } no) return no;
        if (KeepBlocked(ws) is { } blocked) return blocked;
        var keep = KeepPath(ws, full);
        var moved = TextFile.ReplaceScript(full, r.Dlg!, r.Locs, keep);
        return Results.Json(new { ok = true, path, stamp = FileApi.Stamp(full), files = Files(r), moved = moved.Select(Path.GetFileName).ToList(), kept = keep });
    }

    /// 这个包的 4.1.6 原件放哪：编辑器备份文件夹下 4.1.6原件\<包名>\。
    static string KeepDirOf(Workspace ws) =>
        Path.Combine(Backups.Root, KeepDir, Path.GetFileName(Path.TrimEndingDirectorySeparator(ws.QuestDb)));

    /// 4.1.6 原件另存到哪：KeepDirOf\<原文件名>；已经有同名的就加上时间「<名>.<yyyyMMdd-HHmmss>.dlg」
    /// （同一秒里又有就再加 -2、-3…），不覆盖已经留着的。
    static string KeepPath(Workspace ws, string dlg)
    {
        var dir = KeepDirOf(ws);
        var path = Path.Combine(dir, Path.GetFileName(dlg));
        if (!File.Exists(path)) return path;
        var stem = Path.GetFileNameWithoutExtension(dlg) + "." + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
        path = Path.Combine(dir, stem + ".dlg");
        for (var n = 2; File.Exists(path); n++) path = Path.Combine(dir, $"{stem}-{n}.dlg");
        return path;
    }

    /// 原件另存的文件夹（4.1.6原件\ 或它下面的 <包名>\）被一个同名文件挡着、原件没地方另存：写盘前就回 409 keep_blocked
    /// （name = 挡着的那个文件，网页 cv_e_keep_blocked），什么都不写。不挡回 null。
    static IResult? KeepBlocked(Workspace ws)
    {
        var dir = KeepDirOf(ws);
        var hit = new[] { Path.GetDirectoryName(dir)!, dir }.FirstOrDefault(File.Exists);
        return hit == null ? null : Results.Json(new { error = "keep_blocked", name = hit }, statusCode: 409);
    }

    /// 外面那份 4.1.6 剧本：要是完整路径、以 .dlg 结尾、文件名能直接当工作区里的名字（SafeName）。不对回 null。
    static string? Source(string? file)
    {
        if (string.IsNullOrWhiteSpace(file) || !Path.IsPathFullyQualified(file)) return null;
        string full;
        try { full = Path.GetFullPath(file); }
        catch (Exception e) when (e is ArgumentException or NotSupportedException or PathTooLongException) { return null; }
        var name = Path.GetFileName(full);
        return name.EndsWith(".dlg", StringComparison.OrdinalIgnoreCase) && SafeName.Ok(name) ? full : null;
    }

    /// 导入的乐观锁：外面那份 + 工作区里同名的那一捆（在的才算）。预览之后外面那份改过、工作区里多了 / 改了同名的 → 指纹变了 → 409 stale；
    /// 指纹的头是工作区的（FileStamp.Files 的根），换过工作区 → 409 workspace_changed。
    static string ImportStamp(Workspace ws, string src, string target) =>
        FileStamp.Files(ws.Root, ScriptFiles.Bundle(target).Prepend(src).Where(File.Exists).Distinct(StringComparer.OrdinalIgnoreCase));

    /// 导入的几道闸（预览和导入共用）：要有工作区、外面那份对、它在。过了回 null，src / target = 外面那份 / 工作区里同名的 .dlg。
    static IResult? Gate(Workspace ws, string? file, out string src, out string target)
    {
        src = target = "";
        if (!ws.HasRoot) return Results.BadRequest(new { error = "no_workspace" });
        if (Source(file) is not { } s) return Results.BadRequest(new { error = "bad_file", file });
        if (!File.Exists(s)) return Results.NotFound(new { error = "not_found", file });
        src = s;
        target = Path.Combine(ws.Root, Path.GetFileName(s));
        return null;
    }

    /// GET /api/dlg/import?file=…：预览外面那份（不写任何东西）。回 file / name / stamp（导入时带回来）/ text（4.1.6 原文）/ doc（转换后的预览，只能看）/ convert（报告）/
    /// target（工作区里同名的：exists 在不在、old 是不是 4.1.6 写法（是的话导入时原件另存进备份文件夹的 4.1.6原件\）、blank 是不是空文件（空文件走新建、没有整捆的票）、
    /// locs 它有几份译文、same 是不是就是外面这一份）/ assets（拷进内容包的素材清单，见 ScriptAssets.Plan）。
    static IResult Peek(Workspace ws, string? file)
    {
        if (Gate(ws, file, out var src, out var target) is { } no) return no;
        var r = ScriptConvert.FromFile(src, QuestFiles(ws));
        if (!r.Old) return Results.BadRequest(new { error = "not_old", file = src });
        var exists = File.Exists(target);
        return Results.Json(new
        {
            file = src,
            name = Path.GetFileName(target),
            stamp = ImportStamp(ws, src, target),
            text = ScriptFiles.Text(src).TrimStart((char)0xFEFF),
            doc = ScriptConvert.Preview(r) ?? new SDoc { Old = true },
            convert = Report(r, target),
            target = new
            {
                exists,
                old = exists && ScriptRead.IsOldText(ScriptFiles.Text(target)),
                blank = exists && TextFile.Blank(target),
                locs = ScriptFiles.Locs(target).Count,
                same = exists && string.Equals(Path.GetFullPath(target), src, StringComparison.OrdinalIgnoreCase),
            },
            assets = ScriptAssets.Check(Path.GetDirectoryName(src)!, ws.QuestDb, ScriptConvert.Used(r)),
        });
    }

    /// POST /api/dlg/import?file=…&stamp=…[&overwrite=true]：导入。stamp = 预览时给的那个（409 workspace_changed / stale 同上）；
    /// 工作区里已经有同名的 .dlg、没带 overwrite → 409 exists（name、locs = 它有几份译文、old / blank 同预览的 target），网页问过作者再带 overwrite 重发，什么都没动。
    /// 写盘：同名的整捆换掉（换下来的进备份）/ 没有同名的 = 新建（TextFile.ReplaceScript）；然后把素材拷进内容包（只新增、不覆盖）。
    /// 换掉的是工作区里一份 4.1.6 剧本（选的就是它自己，或者同名的另一份 4.1.6）：原件另存进备份文件夹的 4.1.6原件\<包名>\，同就地转换 ——
    /// 它只在工作区里有，进备份只留到下一次保存；5.0 的、空的、本来没有的不存。要存时那个文件夹被一个文件挡着 → 409 keep_blocked，什么都不写。
    /// 成功回 ok / path（工作区里的名字）/ stamp / files / moved / assets（拷完的清单：copy = 拷了的）/ kept（原件另存在哪的完整路径，没存是 null）。
    static IResult Import(Workspace ws, string? file, string? stamp, bool overwrite)
    {
        if (Gate(ws, file, out var src, out var target) is { } no) return no;
        if (stamp != null && !FileStamp.SameRoot(stamp, ws.Root)) return Conflict("workspace_changed");
        if (stamp == null || ImportStamp(ws, src, target) != stamp) return Conflict("stale");
        var old = File.Exists(target) && ScriptRead.IsOldText(ScriptFiles.Text(target));
        if (File.Exists(target) && !overwrite)
            return Results.Json(new { error = "exists", name = Path.GetFileName(target), locs = ScriptFiles.Locs(target).Count, old, blank = TextFile.Blank(target) }, statusCode: 409);
        var r = ScriptConvert.FromFile(src, QuestFiles(ws));
        if (Refuse(r) is { } refused) return refused;
        if (old && KeepBlocked(ws) is { } blocked) return blocked;
        var keep = old ? KeepPath(ws, target) : null;
        var moved = TextFile.ReplaceScript(target, r.Dlg!, r.Locs, keep);
        var assets = ScriptAssets.Apply(Path.GetDirectoryName(src)!, ws.QuestDb, ScriptConvert.Used(r));
        return Results.Json(new
        {
            ok = true, path = Path.GetFileName(target), stamp = FileApi.Stamp(target), files = Files(r),
            moved = moved.Select(Path.GetFileName).ToList(), assets, kept = keep,
        });
    }

    /// POST /api/pick：弹系统的选文件窗口（*.dlg，单选）。不进排队锁（FileApi.MapGuards，同 /live）：窗口开着时别的请求照常走。
    /// 起始目录 = 上次选中的文件所在的文件夹（偏好 import.dir，选中才记），第一次 / 那个文件夹没了 = 工作区。
    /// 回 {file} 选中的完整路径；{cancelled:true} 取消了；409 no_window 这个模式没有窗口（--no-browser / --browser）；409 pick_busy 已经开着一个。
    static async Task<IResult> Pick(Workspace ws)
    {
        if (Interlocked.CompareExchange(ref _picking, 1, 0) != 0) return Conflict("pick_busy");
        try
        {
            var start = ws.Pref(ImportDir) is { } d && Directory.Exists(d) ? d : ws.HasRoot ? ws.Root : null;
            var file = await EditorWindow.PickDlg(start);
            if (file == null) return Conflict("no_window");
            if (file.Length == 0) return Results.Json(new { cancelled = true });
            ws.SetPref(ImportDir, Path.GetDirectoryName(file) ?? "");
            return Results.Json(new { file });
        }
        catch (Exception e) { return FileApi.Fail("[pick] 选文件窗口出错 / file picker failed:", e, null); }
        finally { Volatile.Write(ref _picking, 0); }
    }
}
