using VisitAPI.Quests;

namespace VisitAPI.Server;

/// 「还原备份」页的接口：列出编辑器每次覆盖 / 删除前留的 .bak（原名 + ".bak"，只留最近一代，在数据文件夹的 backups\，见 Backups、AppFolder），
/// 把某一份和现役文件对调（不是覆盖：点错了再点一次就回去；现役已删 = 复活，备份随之用掉）、把文件旁边的老 .bak 搬过去、打开数据文件夹。
/// dlg 区一张票是一捆（.dlg + 各 .loc，存盘时 TextFile.WriteScript 一起换代，还原时整捆对调、一起成功或一起退回）；读不动的票单独标 busy，别的照常列。
public static class BackupApi
{
    /// 每个区的现役目录和后缀。目录拿不到（工作区 / 任务库 / 内容库没设置）就是 null，界面据此解释"为什么空"。
    static (string? Dir, string Suffix)? Area(Workspace ws, string a) => a switch
    {
        "dlg"    => (ws.HasRoot    ? ws.Root : null, ".dlg.bak"),
        "quest"  => (ws.HasQuestDb ? Path.Combine(ws.QuestDb, "quests") : null, ".json.bak"),
        "locale" => (ws.HasQuestDb ? Path.Combine(ws.QuestDb, "locales") : null, ".json.bak"),
        // 提示窗页存的 hints\*.hints；同目录编出来的 *.json 不留备份（随时能重编）
        "hint"   => (ws.HasQuestDb ? Path.Combine(ws.QuestDb, VisitAPI.Script.ScriptHintFile.Dir) : null, ".hints.bak"),
        "bot"    => (ws.HasModDb   ? Path.Combine(ws.ModDb, "CustomBotLoadouts") : null, ".json.bak"),
        // assort.json 就住在内容库根上；只认它自己，别把根下别的 .bak 一起捞进来
        "assort" => (ws.HasModDb   ? ws.ModDb : null, "assort.json.bak"),
        "scheme" => (ws.HasModDb   ? Path.Combine(ws.ModDb, "CustomAssortSchemes") : null, ".json.bak"),
        _ => null,
    };

    static readonly string[] Areas = { "dlg", "quest", "locale", "hint", "bot", "assort", "scheme" };

    /// 老版本留在文件旁边的 .bak：启动和换目录时搬进备份文件夹；任务库的 zones 不上还原页，也一起搬，免得剩一个孤零零的 .bak
    /// （exe 旁边老设置文件的 .bak 归 AppFolder.Adopt 管）。
    public static void Adopt(Workspace ws)
    {
        foreach (var a in Areas)
            if (Area(ws, a) is { } ar && ar.Dir != null) Backups.Adopt(ar.Dir, ar.Suffix);
        if (ws.HasQuestDb) Backups.Adopt(Path.Combine(ws.QuestDb, "zones"), ".json.bak");
    }

    /// 挂三条路由：备份列表（带数据文件夹的路径 data）、还原、用资源管理器打开数据文件夹。
    public static void Map(WebApplication app, Workspace ws)
    {
        app.MapGet("/api/backup", () => Results.Json(new
        {
            ok = true,
            roots = new { root = ws.HasRoot, quest = ws.HasQuestDb, mod = ws.HasModDb },
            areas = Areas.ToDictionary(a => a, a => a == "dlg" ? Scripts(Area(ws, a)!.Value.Dir) : List(Area(ws, a)!.Value)),
            data = AppFolder.Dir,
        }));

        app.MapPost("/api/backup/restore", (RestoreReq r) => Restore(ws, r));
        app.MapPost("/api/data/open", OpenData);
    }

    /// POST /api/data/open：用资源管理器打开数据文件夹（不在先建）；--no-browser 起的（测试 / 无头）不真开，回 opened=false；开不了回 500 + why。
    static IResult OpenData()
    {
        var dir = AppFolder.Dir;
        try
        {
            Directory.CreateDirectory(dir);
            if (Program.NoBrowser) return Results.Json(new { ok = true, opened = false, path = dir });
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(dir) { UseShellExecute = true })?.Dispose();
            return Results.Json(new { ok = true, opened = true, path = dir });
        }
        catch (Exception e)
        {
            Program.Log($"[data] 没打开数据文件夹 / could not open the data folder: {dir}{Environment.NewLine}{e}");
            return Results.Json(new { error = "open_failed", why = e.Message, path = dir }, statusCode: 500);
        }
    }

    /// POST /api/backup/restore：先验（区、文件名、备份还在、快照对得上），现役文件已经不在就复活（Revive），还在就对调（Swap）。
    /// dlg 区按一捆还原（RestoreScript，快照也按整捆验）。
    static IResult Restore(Workspace ws, RestoreReq r)
    {
        if (Area(ws, r.Area ?? "") is not { } ar) return Results.BadRequest(new { error = "bad_area", area = r.Area });
        if (ar.Dir == null) return Results.BadRequest(new { error = "no_dir", area = r.Area });
        var name = r.Name ?? "";
        // ⚠️ 文件名走 SafeName 牢笼、必须以本区的后缀收尾（和兄弟接口同一套）：只拦分隔符的话，
        // `C:x.json.bak` 这种盘符相对路径能把 Move 引到进程当前目录去
        if (!SafeName.Ok(name) || !name.EndsWith(ar.Suffix, StringComparison.OrdinalIgnoreCase))
            return Results.BadRequest(new { error = "bad_name", name });
        var full = Path.Combine(Backups.DirOf(ar.Dir), name);
        if (!File.Exists(full)) return Results.NotFound(new { error = "gone", name });

        var live = Live(ar.Dir, full);
        if (r.Area == "dlg") return RestoreScript(ar.Dir, live, r.Stamp);   // 剧本是一捆
        if (TryStamp(() => RestoreStamp(ar.Dir, full), full, out var busy) is not { } now) return Unreadable(busy);
        if (r.Stamp != now)
            return Results.Json(new { error = "backup_changed" }, statusCode: 409);
        return File.Exists(live) ? Swap(full, live) : Revive(full, live);
    }

    /// 一张票的指纹（要把它的文件读一遍）。读不动（被别的程序独占、没权限）回 null、busy 是原因、栈记进日志
    /// —— 不接的话一份文件被占着，GET /api/backup 整页就是无正文 500（六个区一个都列不出来）。
    static string? TryStamp(Func<string> stamp, string what, out string? busy)
    {
        busy = null;
        try { return stamp(); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Program.Log($"[backup] 读不动 / cannot read: {what}{Environment.NewLine}{e}");
            busy = e.Message;
            return null;
        }
    }

    /// 还原时那张票读不动：照对调失败的口径回（swap_failed + why，网页说「还原失败：原因」），什么都没动。
    static IResult Unreadable(string? why) => Results.Json(new { error = "swap_failed", why }, statusCode: 500);

    /// 现役已删：搬回来＝复活，备份随之用掉。
    static IResult Revive(string full, string live)
    {
        // ⚠️ 上次对调中途失败、又放不回去时，现役被改名成了 .swap 留在那儿：现役看着「已删」，真正最新的那份在 .swap 里 ——
        // 拿备份顶上去就把它埋了。照对调的规矩先拦
        if (File.Exists(live + ".swap")) return Results.BadRequest(new { error = "swap_leftover", name = Path.GetFileName(live + ".swap") });
        // 现役目录可能整个被删了（CustomBotLoadouts / quests…）：先建回来；搬不动也要说原因，别留无正文 500
        try { Directory.CreateDirectory(Path.GetDirectoryName(live)!); File.Move(full, live); }
        catch (Exception e) { return Results.Json(new { error = "swap_failed", why = e.Message }, statusCode: 500); }
        return Results.Json(new { ok = true, revived = true });
    }

    /// 现役还在：三步对调（现役 → .swap，备份 → 现役，.swap → 备份）。哪一步没成都说清楚，原件不丢。
    static IResult Swap(string full, string live)
    {
        var tmp = live + ".swap";
        // ⚠️ 上次中途失败留下的 .swap 是那次的现役文件本体，不能顺手删：报出来让人看一眼
        if (File.Exists(tmp)) return Results.BadRequest(new { error = "swap_leftover", name = Path.GetFileName(tmp) });
        try { File.Move(live, tmp); }                // 第一步没成（现役被别的程序占着）：什么都没动，说原因
        catch (Exception e) { return Results.Json(new { error = "swap_failed", why = e.Message }, statusCode: 500); }
        try { File.Move(full, live); }
        catch (Exception e)                          // 第二步没成：把现役放回去，等于什么都没发生
        {
            // 跨盘 Move 拷到一半失败会留下半截现役：删掉再放回；放不回去就点名原件还在 .swap 里（下次 swap_leftover 会拦住）
            try { if (File.Exists(live)) File.Delete(live); File.Move(tmp, live); }
            catch (Exception e2) { return Results.Json(new { error = "swap_failed", why = e.Message + " / " + e2.Message, leftover = Path.GetFileName(tmp) }, statusCode: 500); }
            return Results.Json(new { error = "swap_failed", why = e.Message }, statusCode: 500);
        }
        try { File.Move(tmp, full); }
        catch                                        // 第三步没成：现役已是备份内容，原现役还在 .swap 里，点名告诉用户
        {
            return Results.Json(new { ok = true, revived = false, leftover = Path.GetFileName(tmp) });
        }
        return Results.Json(new { ok = true, revived = false });
    }

    /// 单文件的区：每个备份一张票。读不动的那张 stamp 是 null、busy 是原因（网页在票上说「被别的程序占着」），别的票照常。
    static object[] List((string? Dir, string Suffix) a) =>
        a.Dir == null || !Directory.Exists(Backups.DirOf(a.Dir)) ? Array.Empty<object>() :
        Directory.GetFiles(Backups.DirOf(a.Dir), "*" + a.Suffix)
            .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
            .Select(object (f) =>
            {
                var stamp = TryStamp(() => RestoreStamp(a.Dir, f), f, out var busy);
                return new { name = Path.GetFileName(f), stamp, time = File.GetLastWriteTimeUtc(f), live = File.Exists(Live(a.Dir, f)), busy };
            }).ToArray();

    /// 备份对应的现役文件：现役目录 + 去掉 ".bak" 的名字。
    static string Live(string dir, string bak) => Path.Combine(dir, Path.GetFileName(bak)[..^4]);

    static string RestoreStamp(string dir, string bak) =>
        FileStamp.Files(dir, File.Exists(Live(dir, bak)) ? [bak, Live(dir, bak)] : [bak]);

    // ───────────────────────── dlg 区：一张票 = 一捆 ─────────────────────────

    /// dlg 区的票：每个 .dlg.bak 一张，带上它这一捆的 .loc。name / time / live 和单文件的区同形（看 .dlg.bak 和现役 .dlg），stamp 按整捆算（只改了一份译文也算变过）；
    /// locs = 这一捆备份里的译文，locsLiveOnly = 现役有、备份没有的译文（对调时挪进备份；复活时不动），locsLive = 现役所有译文（复活时一律不动），busy = 有文件读不动。
    /// 只剩 .loc.bak、没有 .dlg.bak 的不上列表（复活后留在备份里的旧一代，下次存这份剧本时整捆换代换掉）。
    static object[] Scripts(string? dir) =>
        dir == null || !Directory.Exists(Backups.DirOf(dir)) ? [] :
        Directory.GetFiles(Backups.DirOf(dir), "*.dlg.bak")
            .Where(f => f.EndsWith(".dlg.bak", StringComparison.OrdinalIgnoreCase))
            .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
            .Select(object (f) =>
            {
                var members = Backups.ScriptMembers(Live(dir, f));
                var locs = members.Skip(1).ToList();
                var stamp = TryStamp(() => BundleStamp(dir, members), f, out var busy);
                return new
                {
                    name = Path.GetFileName(f),
                    stamp,
                    time = File.GetLastWriteTimeUtc(f),
                    live = File.Exists(members[0]),
                    locs = locs.Where(m => File.Exists(Backups.Of(m))).Select(m => Path.GetFileName(Backups.Of(m))).ToArray(),
                    locsLiveOnly = locs.Where(m => File.Exists(m) && !File.Exists(Backups.Of(m))).Select(Path.GetFileName).ToArray(),
                    locsLive = locs.Where(File.Exists).Select(Path.GetFileName).ToArray(),
                    busy,
                };
            }).ToArray();

    /// 一捆的指纹：每个成员的现役和备份，在的都算。
    static string BundleStamp(string dir, List<string> members) =>
        FileStamp.Files(dir, members.SelectMany(m => new[] { m, Backups.Of(m) }).Where(File.Exists));

    /// 还原一捆剧本：现役 .dlg 在 = 整捆对调（每个成员现役 ↔ 备份，一边有一边没有的挪到另一边，再还原一次回到原样）；
    /// 现役 .dlg 已删 = 复活：搬回 .dlg.bak 和现役没有的语言的 .loc.bak，现役已有的 .loc 和备份里同语言那份都不动。
    /// ⚠️ 复活别改成整捆对调：现役 .loc 换进备份会成没有 .dlg.bak 的孤儿，还原页不列、复活后第一次存盘就清掉，整份译文就没了。
    /// 一起成功或一起退回（Undo 倒着放回）；先拦上次中途失败留下的 .swap（哪个成员的都算，那是当时的现役文件本体）；读不动 → 带原因的 JSON。
    static IResult RestoreScript(string dir, string live, string? stamp)
    {
        var members = Backups.ScriptMembers(live);
        if (TryStamp(() => BundleStamp(dir, members), live, out var busy) is not { } now) return Unreadable(busy);
        if (stamp != now)
            return Results.Json(new { error = "backup_changed" }, statusCode: 409);
        if (members.Select(m => m + ".swap").FirstOrDefault(File.Exists) is { } left)
            return Results.BadRequest(new { error = "swap_leftover", name = Path.GetFileName(left) });
        var revived = !File.Exists(live);
        var done = new List<(string From, string To)>();
        try { foreach (var m in members) if (!revived || !File.Exists(m)) SwapMember(m, done); }   // 复活：现役在的成员不动
        catch (Exception e) { return Undo(done, e); }
        return Results.Json(new { ok = true, revived });
    }

    /// 一个成员：两边都在就三步对调（现役 → .swap，备份 → 现役，.swap → 备份）；只有一边的直接挪到另一边。每一步记进 done。
    static void SwapMember(string live, List<(string From, string To)> done)
    {
        var bak = Backups.Of(live);
        if (File.Exists(live) && File.Exists(bak))
        {
            Step(live, live + ".swap", done);
            Step(bak, live, done);
            Step(live + ".swap", bak, done);
        }
        else if (File.Exists(live)) { Directory.CreateDirectory(Path.GetDirectoryName(bak)!); Step(live, bak, done); }
        else if (File.Exists(bak)) { Directory.CreateDirectory(Path.GetDirectoryName(live)!); Step(bak, live, done); }
    }

    /// 挪一个文件（不覆盖）。目标那儿已经有文件（别的程序刚放的）就别碰它，当这一步失败。
    /// 跨盘的 Move 是「拷 + 删」，拷到一半失败会留下半截目标：原件还在就删掉半截的再报错（同 Swap 第二步）。
    static void Step(string from, string to, List<(string From, string To)> done)
    {
        if (File.Exists(to)) throw new IOException($"目标已有同名文件 / target already exists: {to}");
        try { File.Move(from, to); }
        catch
        {
            if (File.Exists(from) && File.Exists(to)) try { File.Delete(to); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
            throw;
        }
        done.Add((from, to));
    }

    /// 中途失败：已经挪过的按相反的顺序挪回去。都放回去了 = 什么都没发生，回 swap_failed + why。
    /// 有放不回去的：回包和 Swap 同形（swap_failed + why + leftover），leftover 点名内容卡在哪几个文件里（逗号隔开；.swap 在现役目录，.bak 在备份文件夹），
    /// 下次还原时 .swap 会被 swap_leftover 拦住。
    static IResult Undo(List<(string From, string To)> done, Exception failure)
    {
        var stuck = new List<string>();
        var why = new List<string> { failure.Message };
        for (var i = done.Count - 1; i >= 0; i--)
            try { File.Move(done[i].To, done[i].From); }
            catch (Exception e) { why.Add(e.Message); stuck.Add(Path.GetFileName(done[i].To)); }
        if (stuck.Count == 0) return Results.Json(new { error = "swap_failed", why = failure.Message }, statusCode: 500);
        return Results.Json(new { error = "swap_failed", why = string.Join(" / ", why), leftover = string.Join(", ", stuck) }, statusCode: 500);
    }

    public sealed record RestoreReq(string? Area, string? Name, string? Stamp = null);
}
