using System.Text;
using VisitAPI.Compiler;
using VisitAPI.Quests;
using VisitAPI.Script;

namespace VisitAPI.Server;

/// 提示窗页的接口：读写内容包里的 hints\*.hints。
/// 文件是一段一段的（HintBlock：提示 / 看不懂的 / 备注空行），页面改的是提示那几段，别的原样送回来；
/// 读法、标准写法、「没改的照抄原文」在 ScriptHintFile。存完页面自己再调 /api/build（保存即编译，编成 hints\*.json）。
/// 乐观锁、文件名牢笼、先备份再写同别的页（SaveSteps、SafeName、FileBatch）。
public static class HintApi
{
    /// 存盘的请求体。Files：这次要写的文件（文件名 → 它的全部段落）；没送来的文件不动，送来一份一段都没有的 = 删掉那份文件。
    public sealed record SaveReq(string? Stamp, bool Force, Dictionary<string, List<HintBlock>>? Files);

    public static void Map(WebApplication app, Workspace ws)
    {
        app.MapGet("/api/hints", () => Guard(() => List(ws)));
        app.MapPost("/api/hints", (SaveReq r) => Guard(() => Save(ws, r)));
        // 只排不存：页面上「这一行会写成」要看的就是将要写进文件的那几行；写出去读不回原样的（标题里带英文双引号…）回 ok:false + 原因
        app.MapPost("/api/hints/render", (HintBlock b) =>
        {
            if (b.Hint == null) return Results.Json(new { ok = false, why = "no_hint" });
            var lines = ScriptHintFile.Render([b], out var bad);
            return Results.Json(new { ok = lines != null, lines = lines ?? HintFile.Format(b.Hint), why = bad });
        });
    }

    /// 读不动（被别的程序占着、没权限）要说原因，不能只剩一个 500
    static IResult Guard(Func<IResult> run)
    {
        try { return run(); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return FileApi.Fail("[hints] 读写失败 / file error:", e, null); }
    }

    /// GET /api/hints：每份 .hints 的段落，加上页面挑东西要的：任务（名字、目标）、剧本的商人和节点、地图名单、任务状态。
    static IResult List(Workspace ws)
    {
        if (!ws.HasQuestDb) return Results.Json(new { ok = false, error = "no_quest_db", dir = ws.QuestDb });
        var stamp = Stamp(ws);
        var files = ScriptHintFile.Load(ws.QuestDb);
        if (stamp != Stamp(ws)) return Results.Json(new { error = "stale" }, statusCode: 409);
        var loc = new LocaleStore(ws.QuestDb); loc.Load();
        string Say(string key, string fallback) => new[] { loc.Get("ch", key), loc.Get("en", key) }.FirstOrDefault(s => !string.IsNullOrWhiteSpace(s)) ?? fallback;
        return Results.Json(new
        {
            ok = true,
            stamp,
            // 不是内容包（没有 pack.json）的任务库不会编译：页面照样能写，但要说清楚游戏里不会有
            isPack = File.Exists(Path.Combine(ws.QuestDb, "pack.json")),
            pack = Path.GetFileName(Path.TrimEndingDirectorySeparator(ws.QuestDb)),
            dir = Path.Combine(ws.QuestDb, ScriptHintFile.Dir),
            files,
            quests = ScriptHintFile.Quests(ws.QuestDb).Select(q => new
            {
                q.Id, q.Name, q.Key, q.Dup,
                title = Say(q.Id + " name", q.Name),
                conds = q.Conds.Select(c => new { id = c, text = Say(c, "") }),
            }),
            traders = ws.HasRoot ? ScriptHintFile.Traders(ws.Root) : [],
            maps = HintFile.Maps,
            statuses = QuestStatuses.Names,
        });
    }

    static string Stamp(Workspace ws) => FileStamp.Files(ws.QuestDb, ScriptHintFile.Files(ws.QuestDb));

    /// POST /api/hints：验文件名和快照，每份排成行（有一条写出去读不回原样就 400 bad_hint、一份都不写），一个 FileBatch 一起落盘，回新的一份 GET。
    static IResult Save(Workspace ws, SaveReq r)
    {
        if (!ws.HasQuestDb) return Results.BadRequest(new { error = "no_quest_db", dir = ws.QuestDb });
        var sent = r.Files ?? [];
        foreach (var name in sent.Keys)
            if (!SafeName.Ok(name) || !name.EndsWith(ScriptHintFile.Ext, StringComparison.OrdinalIgnoreCase) || name.Length == ScriptHintFile.Ext.Length)
                return Results.BadRequest(new { error = "bad_name", name });
        if (SaveSteps.StaleCheck(r.Stamp, r.Force, ws.QuestDb, () => Stamp(ws), out var accepted) is { } refused) return refused;
        var onDisk = ScriptHintFile.Files(ws.QuestDb).Select(f => Path.GetFileName(f)).ToList();
        var batch = new FileBatch();
        foreach (var (name, blocks) in sent)
        {
            if (SaveSteps.CaseClash(name, onDisk, sent.Keys) is { } clash) return clash;
            if (ScriptHintFile.Render(blocks ?? [], out var bad) is not { } lines) return Results.BadRequest(new { error = "bad_hint", name, why = bad });
            var full = Path.Combine(ws.QuestDb, ScriptHintFile.Dir, name);
            if (lines.Count > 0) batch.Bytes(full, Encode(full, lines));
            else if (File.Exists(full)) batch.Delete(full);
        }
        if (accepted != Stamp(ws)) return Results.Json(new { error = "stale" }, statusCode: 409);
        Directory.CreateDirectory(Path.Combine(ws.QuestDb, ScriptHintFile.Dir));
        if (SaveSteps.Commit(batch, "hints") is { } failed) return failed;
        return List(ws);
    }

    /// 照盘上那份原来的样子写：有 BOM 留 BOM、\r\n 留 \r\n、末尾没有换行的不添（记事本存的文件，没改的地方一个字节都不动）。新文件 = 无 BOM、\n。
    static byte[] Encode(string full, List<string> lines)
    {
        var old = File.Exists(full) ? File.ReadAllBytes(full) : [];
        var bom = old.Length >= 3 && old[0] == 0xEF && old[1] == 0xBB && old[2] == 0xBF;
        var nl = old.AsSpan().IndexOf("\r\n"u8) >= 0 ? "\r\n" : "\n";
        var open = old.Length > (bom ? 3 : 0) && old[^1] != (byte)'\n';
        var text = string.Join(nl, lines) + (open ? "" : nl);
        return [.. bom ? Encoding.UTF8.GetPreamble() : [], .. Encoding.UTF8.GetBytes(text)];
    }
}
