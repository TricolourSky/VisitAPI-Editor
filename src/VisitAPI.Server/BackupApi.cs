using VisitAPI.Quests;

namespace VisitAPI.Server;

/// <summary>
/// 「还原备份」的接口（SEC.06 那一页的后端）。
///
/// 编辑器每次覆盖 / 删除文件前都会留一份备份（原名 + ".bak"，只留最近一代），10-26 起统一住在
/// exe 旁边的 visitapi-editor-backups\（见 <see cref="Backups"/>），不再散在模组文件夹里。
/// 写点散在六处：.dlg 保存、.dlg 挂任务、任务、文案、BOT 服装、货架。这里只做三件事：
/// 把它们扫出来列给界面；把某一份**和现役文件对调**；把老版本留在文件旁边的 .bak 搬过去。
///
/// 对调而不是覆盖 —— 还原完备份里存的是刚被换下来的那份，点错了再点一次就回去了
/// （「不默默覆盖」的老口径在这页的形态）。现役文件已经不在的（删除前留的那份），
/// 还原＝把文件搬回来＝复活，备份随之用掉。
/// </summary>
public static class BackupApi
{
    /// <summary>每个区的现役目录和后缀。目录拿不到（工作区 / 任务库 / 内容库没设置）就是 null，界面据此解释"为什么空"。</summary>
    static (string? Dir, string Suffix)? Area(Workspace ws, string a) => a switch
    {
        "dlg"    => (ws.HasRoot    ? ws.Root : null, ".dlg.bak"),
        "quest"  => (ws.HasQuestDb ? Path.Combine(ws.QuestDb, "quests") : null, ".json.bak"),
        "locale" => (ws.HasQuestDb ? Path.Combine(ws.QuestDb, "locales") : null, ".json.bak"),
        "bot"    => (ws.HasModDb   ? Path.Combine(ws.ModDb, "CustomBotLoadouts") : null, ".json.bak"),
        // assort.json 就住在内容库根上；只认它自己，别把根下别的 .bak 一起捞进来
        "assort" => (ws.HasModDb   ? ws.ModDb : null, "assort.json.bak"),
        "scheme" => (ws.HasModDb   ? Path.Combine(ws.ModDb, "CustomAssortSchemes") : null, ".json.bak"),
        _ => null,
    };

    static readonly string[] Areas = { "dlg", "quest", "locale", "bot", "assort", "scheme" };

    /// <summary>老版本把 .bak 留在文件旁边：启动和换目录时搬进备份文件夹（SORA 10-26 选的做法）。
    /// 任务库的 zones 和 exe 旁边的设置文件不上还原页，也一起搬，免得各自剩一个孤零零的 .bak。</summary>
    public static void Adopt(Workspace ws)
    {
        foreach (var a in Areas)
            if (Area(ws, a) is { } ar && ar.Dir != null) Backups.Adopt(ar.Dir, ar.Suffix);
        if (ws.HasQuestDb) Backups.Adopt(Path.Combine(ws.QuestDb, "zones"), ".json.bak");
        Backups.Adopt(AppContext.BaseDirectory, "visitapi-editor.txt.bak");
    }

    public static void Map(WebApplication app, Workspace ws)
    {
        app.MapGet("/api/backup", () => Results.Json(new
        {
            ok = true,
            roots = new { root = ws.HasRoot, quest = ws.HasQuestDb, mod = ws.HasModDb },
            areas = Areas.ToDictionary(a => a, a => List(Area(ws, a)!.Value)),
        }));

        app.MapPost("/api/backup/restore", (RestoreReq r) =>
        {
            if (Area(ws, r.Area ?? "") is not { } ar) return Results.BadRequest(new { error = "bad_area", area = r.Area });
            if (ar.Dir == null) return Results.BadRequest(new { error = "no_dir", area = r.Area });
            var name = r.Name ?? "";
            // 文件名走 SafeName 牢笼、必须以本区的后缀收尾 —— 和兄弟接口同一套，不开新口子
            //（原来只拦分隔符，`C:x.json.bak` 这种盘符相对路径能把 Move 引到进程当前目录去，2026-09-08 审查）
            if (!SafeName.Ok(name) || !name.EndsWith(ar.Suffix, StringComparison.OrdinalIgnoreCase))
                return Results.BadRequest(new { error = "bad_name", name });
            var full = Path.Combine(Backups.DirOf(ar.Dir), name);
            if (!File.Exists(full)) return Results.NotFound(new { error = "gone", name });

            var live = Live(ar.Dir, full);
            if (r.Stamp != RestoreStamp(ar.Dir, full))
                return Results.Json(new { error = "backup_changed" }, statusCode: 409);
            if (!File.Exists(live))                      // 现役已删：搬回来＝复活，备份随之用掉
            {
                // 现役目录可能整个被删了（CustomBotLoadouts / quests…）：先建回来；搬不动也要说原因，别留无正文 500（10-29）
                try { Directory.CreateDirectory(Path.GetDirectoryName(live)!); File.Move(full, live); }
                catch (Exception e) { return Results.Json(new { error = "swap_failed", why = e.Message }, statusCode: 500); }
                return Results.Json(new { ok = true, revived = true });
            }
            var tmp = live + ".swap";                    // 三步对调
            // 上次中途失败留下的 .swap 是**那次的现役文件本体**，不能顺手删（原来是删的，2026-09-09 审查）：报出来让人看一眼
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
        });
    }

    static object[] List((string? Dir, string Suffix) a) =>
        a.Dir == null || !Directory.Exists(Backups.DirOf(a.Dir)) ? Array.Empty<object>() :
        Directory.GetFiles(Backups.DirOf(a.Dir), "*" + a.Suffix)
            .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
            .Select(object (f) => new
            {
                name = Path.GetFileName(f),
                stamp = RestoreStamp(a.Dir, f),
                time = File.GetLastWriteTimeUtc(f),
                live = File.Exists(Live(a.Dir, f)),
            }).ToArray();

    /// <summary>备份对应的现役文件：现役目录 + 去掉 ".bak" 的名字。</summary>
    static string Live(string dir, string bak) => Path.Combine(dir, Path.GetFileName(bak)[..^4]);

    static string RestoreStamp(string dir, string bak) =>
        FileStamp.Files(dir, File.Exists(Live(dir, bak)) ? [bak, Live(dir, bak)] : [bak]);

    public sealed record RestoreReq(string? Area, string? Name, string? Stamp = null);
}
