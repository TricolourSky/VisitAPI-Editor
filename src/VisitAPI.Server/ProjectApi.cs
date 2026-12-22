namespace VisitAPI.Server;

/// 「工程」接口：把两个库（任务库 / 内容库，可以是不同模组）存成一份 .vaproj（键=值）一键切换，免得给 A 写任务、商人改在 B 头上；
/// 剧本目录跟着任务库走，不进工程，老工程文件里的 root= 行打开时忽略。
/// ⚠️ 打开要先全验、后应用：SetQuestDb / SetModDb 会自动建目录，连着调会「切了一半」，换机器 / 换盘符时还会建出一棵空树 —— 有一条不在就整个不动、报哪条缺。
/// 最近列表存 pref.recent.0..4：visitapi-editor.txt 的陌生顶层键会被旧版 Save() 静默抹掉，只有 pref.* 能跨版本往返。
public static class ProjectApi
{
    /// 挂三条路由：现在的三个根和最近的工程、存成工程、打开工程。
    public static void Map(WebApplication app, Workspace ws)
    {
        app.MapGet("/api/project", () => Results.Json(new
        {
            ok = true,
            eft = ws.EftRoot,
            current = new { root = ws.Root, quests = ws.QuestDb, mods = ws.ModDb },
            recent = Recent(ws).Select(object (p) => new { path = p, name = NameOf(p), ok = File.Exists(p) }),
        }));
        app.MapPost("/api/project/save", (SaveReq r) => Save(ws, r));
        app.MapPost("/api/project/open", (OpenReq r) => Open(ws, r));
    }

    /// POST /api/project/save：现在这两个库存成一份 .vaproj（name / quests / mods 三行），记进最近列表。
    static IResult Save(Workspace ws, SaveReq r)
    {
        if ((r.Name ?? "").IndexOfAny(['\r', '\n']) >= 0) return Results.BadRequest(new { error = "bad_name" });
        var path = (r.Path ?? "").Trim();
        if (!path.EndsWith(".vaproj", StringComparison.OrdinalIgnoreCase))
            return Results.BadRequest(new { error = "bad_path", path });
        // 两个库不齐存出来就是残的，打开时必然报缺——不如存的时候就说清楚
        if (!ws.HasQuestDb || !ws.HasModDb)
            return Results.BadRequest(new { error = "roots_missing" });
        try
        {
            var full = Path.GetFullPath(path);
            var dir = Path.GetDirectoryName(full);
            if (string.IsNullOrEmpty(dir)) return Results.BadRequest(new { error = "bad_path", path });
            Directory.CreateDirectory(dir);
            var name = (r.Name ?? "").Trim();
            if (name.Length == 0) name = Path.GetFileNameWithoutExtension(full);
            // 全站口径：先 .tmp 再顶上、覆盖前留一代（在编辑器的备份文件夹里）——TextFile 一步到位
            Quests.TextFile.Write(full, string.Join("\n", "name=" + name, "quests=" + ws.QuestDb, "mods=" + ws.ModDb) + "\n");
            Remember(ws, full);
            return Results.Json(new { ok = true, path = full, name });
        }
        catch (Exception e) { return Results.BadRequest(new { error = "write_fail", detail = e.Message }); }
    }

    /// POST /api/project/open：读一份 .vaproj，两个库都在才一起换上（先全验、后应用，见类上的注释；root= 行忽略），记进最近列表。
    static IResult Open(Workspace ws, OpenReq r)
    {
        string full;
        try { full = Path.GetFullPath((r.Path ?? "").Trim()); }
        catch { return Results.BadRequest(new { error = "bad_path", path = r.Path }); }
        if (!full.EndsWith(".vaproj", StringComparison.OrdinalIgnoreCase))
            return Results.BadRequest(new { error = "bad_path", path = r.Path });
        if (!File.Exists(full)) return Results.NotFound(new { error = "gone", path = full });

        var d = ReadVaproj(full);
        var quests = d.GetValueOrDefault("quests", "");
        var mods = d.GetValueOrDefault("mods", "");
        var missing = new List<string>();
        if (!Directory.Exists(quests)) missing.Add("quests");
        if (!Directory.Exists(mods)) missing.Add("mods");
        if (missing.Count > 0) return Results.BadRequest(new { error = "dir_missing", missing });

        if (!ws.OpenProject(quests, mods)) return Results.BadRequest(new { error = "dir_unusable" });
        Remember(ws, full);
        // 网页只拿名字说一句「已打开」，接着整页重载、各页自己重读三个根
        return Results.Json(new { ok = true, name = d.GetValueOrDefault("name", Path.GetFileNameWithoutExtension(full)) });
    }

    /// .vaproj 的「键=值」行读成表（键不分大小写，两边去空白；没有等号、等号在开头的行不算）。
    static Dictionary<string, string> ReadVaproj(string full)
    {
        var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var raw in File.ReadAllLines(full))
        {
            var i = raw.IndexOf('=');
            if (i > 0) d[raw.Substring(0, i).Trim()] = raw.Substring(i + 1).Trim();
        }
        return d;
    }

    static string[] Recent(Workspace ws) => Enumerable.Range(0, 5)
        .Select(i => ws.Pref("recent." + i) ?? "")
        .Where(v => v.Length > 0).ToArray();

    /// 去重置顶，最多留 5 条；空值＝把多余的槽位清掉。
    static void Remember(Workspace ws, string path)
    {
        var list = new[] { path }
            .Concat(Recent(ws).Where(p => !p.Equals(path, StringComparison.OrdinalIgnoreCase)))
            .Take(5).ToArray();
        for (var i = 0; i < 5; i++) ws.SetPref("recent." + i, i < list.Length ? list[i] : "");
    }

    /// 列最近工程时把 name= 那行读出来当显示名；读不动就退回文件名。
    static string NameOf(string p)
    {
        try
        {
            foreach (var l in File.ReadAllLines(p))
                if (l.StartsWith("name=", StringComparison.OrdinalIgnoreCase)) return l.Substring(5).Trim();
        }
        catch { /* 文件坏了就用文件名，列表不因为一条烂档整个空掉 */ }
        return Path.GetFileNameWithoutExtension(p);
    }

    public sealed record SaveReq(string? Path, string? Name);
    public sealed record OpenReq(string? Path);
}
