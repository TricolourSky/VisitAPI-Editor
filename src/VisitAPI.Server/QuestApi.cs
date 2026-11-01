using System.Text.Json.Nodes;
using VisitAPI.Quests;

namespace VisitAPI.Server;

/// <summary>
/// 任务相关的接口。
///
/// 任务和 .dlg 不住在一起（见 Workspace 的注释），所以这里用的是 QuestDb 那个根。
/// 令牌闸门和路径牢笼沿用 FileApi 那一套，不另开口子。
/// </summary>
public static class QuestApi
{
    /// <summary>
    /// SPT_Data 只读且不小（两份全局文案各 2.8MB + 物品表 527KB），
    /// 每个请求 new 一个等于每次重解析一遍。按路径缓存住，换工作区才重建。
    /// </summary>
    /// 路径和实例放同一个字段里整体换掉，免得两个请求同时进来把两者配错对。
    static (string Path, SptData Data)? _spt;
    static SptData Spt(Workspace ws)
    {
        var cur = _spt;
        if (cur is { } c && c.Path == ws.SptData) { c.Data.Refresh(); return c.Data; }
        var made = (ws.SptData, new SptData(ws.SptData));
        made.Item2.Refresh();
        _spt = made;
        return made.Item2;
    }

    /// <summary>savageRole 的取值表要扫 5.8MB 的原版任务文件，扫一次就按文件路径记住。</summary>
    static (string Path, string[] Roles)? _roles;

    static void CollectRoles(JsonNode? n, SortedSet<string> into)
    {
        if (n is JsonObject o)
            foreach (var (k, v) in o)
            {
                if (k == "savageRole" && v is JsonArray a)
                    foreach (var x in a) { if (x is JsonValue jv && jv.TryGetValue<string>(out var s) && s.Length > 0) into.Add(s); }
                else CollectRoles(v, into);
            }
        else if (n is JsonArray arr) foreach (var x in arr) CollectRoles(x, into);
    }

    /// <summary>
    /// SPT 自带 + 自定义（mod 的 db\traders / .dlg 的 trader 行 / 现有任务里用过的）。
    /// 只列自带的话，用了自定义商人的作者在界面上只能看到"未知商人"，连改都改不了。
    /// source 一并带出去，界面要靠它提醒"这个不一定是真商人"。
    /// </summary>
    static (object[] List, HashSet<string> Known) AllTraders(Workspace ws, SptData spt, QuestStore quests)
    {
        var sptList = spt.Ok ? spt.Traders() : [];
        var sptIds = sptList.Select(t => t.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var used = quests.All().Select(x => Str(x.Quest, "traderId")).Where(s => s.Length > 0);
        var custom = CustomTraders.Scan(ws.EftRoot, ws.Root, used, sptIds);

        var list = sptList.Select(object (t) => new { id = t.Id, zh = t.Zh, en = t.En, source = "spt", from = "" })
            .Concat(custom.Select(object (c) => new
            {
                id = c.Id,
                zh = c.Zh.Length > 0 ? c.Zh : c.Id[..Math.Min(8, c.Id.Length)],
                en = c.En.Length > 0 ? c.En : c.Id[..Math.Min(8, c.Id.Length)],
                source = c.Source, from = c.From,
            })).ToArray();

        // "确实找得到"的 = SPT 自带 + mod 注册的 + **作者手动确认过的**。
        // 最后那一类不能少：给还没装 / 还没适配当前 SPT 版本的商人 mod 写任务是正常作法，
        // 光凭"这台机器上扫不到"就一直报警，只会把作者训练成无视所有警告。
        var known = sptIds;
        foreach (var c in custom.Where(x => x.Source == "mod")) known.Add(c.Id);
        foreach (var t in ws.KnownTraders) known.Add(t);
        return (list, known);
    }

    static string Str(System.Text.Json.Nodes.JsonObject q, string k) =>
        q[k] is System.Text.Json.Nodes.JsonValue v && v.TryGetValue<string>(out var s) ? s : "";

    public static void Map(WebApplication app, Workspace ws)
    {
        // 任务库放哪由作者定：列出这台机器上能放的地方，界面拿去让他挑
        app.MapGet("/api/quests/roots", () => Results.Json(new
        {
            eft = ws.EftRoot,
            current = ws.QuestDb,
            found = ws.ScanQuestRoots().Select(x => new { path = x.Path, mod = x.Mod, hasQuests = x.HasQuests }),
        }));

        // "这个商人我认识"：给还没装 / 还没适配的商人 mod 留的出口，标记后不再报 unknown_trader
        app.MapPost("/api/quests/trader-ok", (AckReq r) =>
        {
            if (!QuestValidator.IsMongoId(r.Id)) return Results.BadRequest(new { error = "bad_id", id = r.Id });
            ws.AckTrader(r.Id, r.On);
            return Results.Json(new { ok = true, known = ws.KnownTraders });
        });

        // 任务图：列出两个来源。SPT 自带那份一定能用；模组那份要看模组自己注不注册（见 QuestImages 注释）
        app.MapGet("/api/quests/images", () =>
        {
            var sptDir = QuestImages.SptDir(ws.EftRoot);
            var modDir = QuestImages.ModDir(ws.QuestDb);
            return Results.Json(new
            {
                spt = new { dir = Path.GetDirectoryName(sptDir), files = QuestImages.Routes(sptDir) },
                mod = new
                {
                    dir = Path.GetDirectoryName(modDir),
                    name = QuestImages.ModName(ws.QuestDb),
                    files = QuestImages.Routes(modDir),
                    // VisitAPI-Server 会替作者注册；别的模组得自己调 AddRoute，界面据此提示
                    registers = QuestImages.Registers(ws.QuestDb),
                },
            });
        });

        // 缩略图的字节。**不能挂在 /api 下面**：那道闸门要 X-Token 头，而 <img src> 发不了自定义头，
        // 所以和 /media 一样把令牌走查询串。只认裸文件名，路径拼接在服务端做（见 QuestImages.Resolve）。
        // t 必须可空：声明成必填时缺参数会被框架挡成 400，403 才是这里该说的话
        app.MapGet("/qimg", (string? src, string? name, string? t) =>
        {
            if (t != ws.Token) return Results.StatusCode(403);
            // src 省略＝两边都找（任务卡上那张预览就是这么来的，它只知道 json 里那个值）
            var full = src switch
            {
                "mod" => QuestImages.Resolve(QuestImages.ModDir(ws.QuestDb), name ?? ""),
                "spt" => QuestImages.Resolve(QuestImages.SptDir(ws.EftRoot), name ?? ""),
                _ => QuestImages.ResolveAny(ws.EftRoot, ws.QuestDb, name ?? ""),
            };
            return full == null ? Results.NotFound() : Results.File(full, QuestImages.Mime(full));
        });

        app.MapPost("/api/quests/root", (RootReq r) =>
            ws.SetQuestDb(r.Path)
                ? Results.Json(new { ok = true, dir = ws.QuestDb })
                : Results.BadRequest(new { error = "bad_dir", path = r.Path }));

        app.MapGet("/api/quests", () =>
        {
            if (!ws.HasQuestDb) return Results.Json(new { ok = false, dir = ws.QuestDb });
            var stamp = Stamp(ws);
            var (quests, loc) = Load(ws);
            if (stamp != Stamp(ws)) return Results.Json(new { error = "stale" }, statusCode: 409);
            var spt = Spt(ws);
            var (traders, known) = AllTraders(ws, spt, quests);
            return Results.Json(new
            {
                ok = true,
                dir = ws.QuestDb,
                stamp,
                files = quests.Files.Keys.OrderBy(x => x, StringComparer.OrdinalIgnoreCase),
                rawFiles = quests.Files,
                brokenFiles = quests.Broken.Keys,
                visitApiDb = QuestImages.Registers(ws.QuestDb),
                zones = QuestZones.Scan(ws.QuestDb).Zones,
                owner = quests.Owner,
                // 不能用 ToDictionary：同一个 id 出现在两个文件里它会直接抛，
                // 而那正是 dup_id 那条校验要提示的场景 —— 用户会拿到 500 而不是一句人话。
                // 后来者覆盖，和 Owner 的口径保持一致。
                quests = Flatten(quests),
                locales = loc.Langs,
                traders,
                knownTraders = ws.KnownTraders,     /* 界面要靠它显示"已标记为认识" */
                maps = spt.Ok ? spt.Maps() : [],
                areas = spt.Ok ? spt.Areas() : [],   /* 藏身处设备表：HideoutArea 目标/门槛挑设备用 */
                exits = spt.Ok ? spt.Exits() : [],   /* 各图撤离点：幸存撤离 / 击杀目标限定地图、指定撤离点用 */
                botGroups = ModBotGroups.Scan(ws.EftRoot),   /* 模组 BOT 击杀组（09-15）：装了 BlackDivision 才有；高级参数「目标角色」和目标行的组名用 */
                issues = Validate(ws, quests, loc, known),
                sptData = spt.Ok ? ws.SptData : null,
            });
        });

        // 物品表单独一条：4000 多件，几百 KB，不该跟着每次列任务一起来回搬
        app.MapGet("/api/quests/items", () =>
        {
            var spt = Spt(ws);
            var (cats, items) = spt.Ok ? spt.Handbook() : (new List<CatRow>(), new List<ItemRow>());
            // 模组离线注册的物品接在原版表后面（WTT CustomItems 约定，见 ModItems），带 mod 字段；已在原版表里的 id 不重复列。
            // 中英名缺一边就拿另一边顶：选择器两列都得有字，别露 24 位 hex
            var known = items.Select(i => i.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var mod = ModItems.Scan(ws.EftRoot).Where(m => known.Add(m.Id))
                .Select(object (m) => new { id = m.Id, cat = m.Cat, zh = m.Zh.Length > 0 ? m.Zh : m.En, en = m.En.Length > 0 ? m.En : m.Zh, price = m.Price, mod = m.Mod });
            var rows = items.Select(object (i) => i).Concat(mod).ToArray();
            return Results.Json(new { ok = spt.Ok || rows.Length > 0, cats, items = rows });
        });

        // Kills 目标的 savageRole 选项。**从原版任务里提取**而不是列 bots\types 目录 ——
        // 任务里写的是 WildSpawnType 的大小写（bossKilla），目录名全小写（bosskilla），
        // 照目录列会让作者写出对不上号的值；49 种取值里还有 4.1 新角色，硬编码会过期。
        app.MapGet("/api/quests/roles", () =>
        {
            var file = ws.SptData.Length == 0 ? "" : Path.Combine(ws.SptData, "templates", "quests.json");
            if (file.Length == 0 || !File.Exists(file))
                return Results.Json(new { ok = false, roles = Array.Empty<string>() });
            if (_roles is { } c && c.Path == file) return Results.Json(new { ok = true, roles = c.Roles });
            var set = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
            // 原版 quests.json 坏了/半截（SPT 升级中途）不该让高级参数面板 500，退回"没有选项"
            try { CollectRoles(JsonNode.Parse(System.Text.Encoding.UTF8.GetString(JsonBytes.Read(file))), set); }
            catch { return Results.Json(new { ok = false, roles = Array.Empty<string>() }); }
            var made = (file, set.ToArray());
            _roles = made;
            return Results.Json(new { ok = true, roles = made.Item2 });
        });

        app.MapPost("/api/quests", (SaveReq r) => Save(ws, r));

        // 10-01 章节「加一步：去某地踩点」：往任务库的 zones 文件追加一个到达区域（QuestZones.Add：只在文末插一段，别的原样），回最新的区域表
        app.MapPost("/api/quests/zone", (ZoneReq r) =>
            !ws.HasQuestDb ? Results.BadRequest(new { error = "no_quest_db" })
            : QuestZones.Add(ws.QuestDb, r.Id ?? "", r.Map ?? "", [r.X, r.Y, r.Z], [r.Sx, r.Sy, r.Sz]) is { } err ? Results.BadRequest(new { error = err })
            : Results.Json(new { ok = true, zones = QuestZones.Scan(ws.QuestDb).Zones }));

        // ── 任务 ↔ 对话 ──
        // .dlg 住在工作区（ws.Root），任务住在 QuestDb，是两个根，别搞混
        app.MapGet("/api/quests/links", () =>
        {
            var native = NativeDialogues.Scan(ws.QuestDb, ws.SptData);
            if (!ws.HasRoot && !QuestImages.Registers(ws.QuestDb)) return Results.Json(new { ok = false });
            var stamp = ws.HasRoot ? FileStamp.Files(ws.Root, DlgLinks.Files(ws.Root)) : null;
            var (links, trigs, broken, _) = DlgLinks.Scan(ws.Root);
            var nodes = Nodes(ws.Root);
            if (ws.HasRoot && stamp != FileStamp.Files(ws.Root, DlgLinks.Files(ws.Root)))
                return Results.Json(new { error = "stale" }, statusCode: 409);
            return Results.Json(new
            {
                ok = true,
                files = DlgLinks.Files(ws.Root).Select(Path.GetFileName),
                links, triggers = trigs, broken,
                nodes, stamp, canAttach = ws.HasRoot, native,
            });
        });

        app.MapPost("/api/quests/link", (LinkReq r) =>
        {
            if (!ws.HasRoot) return Results.BadRequest(new { error = "no_workspace" });
            // 文件名走 SafeName 牢笼：.dlg 只在工作区根下，不该出现路径（含 C:x.dlg 这种盘符相对路径）
            if (!SafeName.Ok(r.File) || !r.File.EndsWith(".dlg", StringComparison.OrdinalIgnoreCase)
                || Path.GetFileNameWithoutExtension(r.File).Length != 24)
                return Results.BadRequest(new { error = "bad_name", name = r.File });
            // 快照必须是 /api/quests/links 刚给的那份（整个工作区的 .dlg 指纹）：别处改过任何一份就先刷新再挂，别拿旧选项序号往错的行上写。
            // 先验请求形状再验快照：坏请求不管快照新旧都是 400
            if (r.Stamp == null || r.Stamp != FileStamp.Files(ws.Root, DlgLinks.Files(ws.Root)))
                return Results.Json(new { error = "stale" }, statusCode: 409);
            // 解析失败（作者手写坏的 .dlg）不许 500：兄弟调用 Scan 有 broken 机制，这里同口径回一句
            string? err;
            try { err = DlgLinks.Apply(ws.Root, r.File, r.Node, r.Opt, r.Action, r.QuestId, r.Add); }
            catch (Exception e) { return Results.BadRequest(new { error = "broken_file", name = r.File, why = e.Message }); }
            if (err != null) return Results.BadRequest(new { error = err });
            var (links, trigs, _, _) = DlgLinks.Scan(ws.Root);
            return Results.Json(new { ok = true, links, triggers = trigs });
        });
    }

    /// <summary>
    /// 每个 .dlg 的节点和选项，给"挂到哪个选项"那个两步选择器用。
    /// 读不动的文件**跳过就好**：兄弟调用 <see cref="DlgLinks.Scan"/> 已经把它记进 broken
    /// 并随同一个回包送给界面了。这里再抛一次的话，一份坏文件就能让整页挂接 500 ——
    /// 而那正是 broken 那套机制要避免的。
    /// </summary>
    static object Nodes(string dlgDir) =>
        DlgLinks.Files(dlgDir).Select(p =>
        {
            VisitAPI.Dialog.DialogTree t;
            try { t = VisitAPI.Dialog.DialogParser.Parse(File.ReadAllText(p), null); }
            catch { return null; }
            return (object)new
            {
                file = Path.GetFileName(p),
                trader = t.DisplayName,
                nodes = t.Nodes.Values.Where(n => n.Options.Count > 0).Select(n => new
                {
                    name = n.Name,
                    npc = n.NpcText,
                    opts = n.Options.Select(o => new { text = o.Text, acts = ActNames(o) }),
                }),
            };
        }).Where(x => x != null).ToArray();

    static string[] ActNames(VisitAPI.Dialog.DialogOption o) =>
        new[] { o.AcceptId != null ? "accept" : null, o.CompleteId != null ? "complete" : null,
                o.HandoverId != null ? "handover" : null, o.SetStatusId != null ? "setstatus" : null }
        .Where(x => x != null).ToArray()!;

    public sealed record LinkReq(string File, string Node, int Opt, string Action, string QuestId, bool Add, string? Stamp = null);
    public sealed record RootReq(string Path);
    public sealed record AckReq(string Id, bool On);

    static Dictionary<string, JsonNode?> Flatten(QuestStore q)
    {
        // 和 Owner / QuestStore.All 同口径：id 不分大小写；不是对象的条目不送前端（`"abc": 5` 这种脏数据
        // 会让 questPage 读 q.traderId 当场崩），校验器另有 bad_entry 把它报出来
        var d = new Dictionary<string, JsonNode?>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in q.Files.Values)
            foreach (var kv in file) if (kv.Value is JsonObject) d[kv.Key] = kv.Value;
        return d;
    }

    static (QuestStore, LocaleStore) Load(Workspace ws)
    {
        var q = new QuestStore(ws.QuestDb); q.Load();
        var l = new LocaleStore(ws.QuestDb); l.Load();
        return (q, l);
    }

    /// <summary>
    /// 盘上这批文件的"指纹"：文件名 + 修改时间。
    /// 编辑器开着的时候有人在外面改了同一批文件（手改、装 mod、另一个编辑器窗口），
    /// 保存就会把人家的改动整个盖掉 —— 拿它做一次乐观锁，对不上就先问一句。
    /// </summary>
    static string Stamp(Workspace ws)
    {
        var dirs = new[] { Path.Combine(ws.QuestDb, "quests"), Path.Combine(ws.QuestDb, "locales") };
        return FileStamp.Files(ws.QuestDb, dirs.Where(Directory.Exists).SelectMany(d => Directory.GetFiles(d, "*.json")));
    }

    static IResult Save(Workspace ws, SaveReq r)
    {
        if (!ws.HasQuestDb) return Results.BadRequest(new { error = "no_quest_db", dir = ws.QuestDb });
        // 先验请求形状再验快照：文件名不合规的请求不管快照新旧都是 400（下面那道更全的检查要先读盘，这里只是提前拦）
        foreach (var name in (r.Files ?? []).Keys)
            if (!SafeName.Ok(name) || !name.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                return Results.BadRequest(new { error = "bad_name", name });
        if (r.Stamp != null && !FileStamp.SameRoot(r.Stamp, ws.QuestDb))
            return Results.Json(new { error = "workspace_changed" }, statusCode: 409);
        var acceptedStamp = Stamp(ws);
        if (r.Stamp == null || (!r.Force && r.Stamp != acceptedStamp))
            return Results.Json(new { error = "stale" }, statusCode: 409);

        var (quests, loc) = Load(ws);
        // 文案文件读不动的时候不许写：拿空对象覆盖等于把作者整份文案清空
        if (loc.Broken.Count > 0)
            return Results.BadRequest(new { error = "broken_locale", langs = loc.Broken.Keys });
        // 盘上同一个 id 在两份文件里（dup_id）时不许保存：前端按 owner 只把它装进一份，
        // 另一份收到去掉它的内容甚至 {} → 那份文件被删。要在**应用请求之前**按盘上状态判，判晚了就看不见了
        var dup = quests.All().GroupBy(x => x.Id, StringComparer.OrdinalIgnoreCase).FirstOrDefault(g => g.Count() > 1);
        if (dup != null) return Results.BadRequest(new { error = "dup_id", id = dup.Key });

        foreach (var (name, content) in r.Files ?? [])
        {
            if (quests.Broken.ContainsKey(name)) return Results.BadRequest(new { error = "broken_file", name });
            var clash = quests.Files.Keys.Concat((r.Files ?? []).Keys)
                .FirstOrDefault(k => k != name && k.Equals(name, StringComparison.OrdinalIgnoreCase));
            if (clash != null) return Results.BadRequest(new { error = "bad_name", name, existing = clash });
            // 文件名走 SafeName 牢笼（不带目录、不许 ..、不许盘符相对路径/ADS/尾点）
            if (!SafeName.Ok(name) || !name.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                return Results.BadRequest(new { error = "bad_name", name });
            if (ws.ResolveQuest(Path.Combine("quests", name)) == null)
                return Results.BadRequest(new { error = "bad_name", name });
            var value = content;
            if (r.BaseFiles?.TryGetValue(name, out var baseline) == true && quests.Files.TryGetValue(name, out var original))
                value = (JsonObject)JsonPreserve.Merge(original, baseline, content)!;
            else if (quests.Files.TryGetValue(name, out var old))
                foreach (var (key, item) in old.Where(p => p.Value is not JsonObject && !value.ContainsKey(p.Key)))
                    value[key] = item?.DeepClone();
            JsonPreserve.Parse(value.ToJsonString());
            quests.Files[name] = value;
        }
        // 10-16：库里实际有的语言（jp / ru…）都收，不再只认 ch / en；前端送来一种库里还没有的语言就当新文件
        foreach (var (lang, content) in r.Locales ?? [])
            if (LocaleStore.Known.Contains(lang) || loc.Langs.ContainsKey(lang))
            {
                var value = r.BaseLocales?.TryGetValue(lang, out var baseline) == true
                    ? (JsonObject)JsonPreserve.Merge(loc.Langs.TryGetValue(lang, out var live) ? live : new JsonObject(), baseline, content)! : content;
                JsonPreserve.Parse(value.ToJsonString());
                loc.Langs[lang] = value;
            }

        // 只写这次送来的文件。盘上有、但请求里没有的文件不动 ——
        // 删任务不能靠"没发过来"来推断，界面要**明确送一个空对象**表示"这份文件空了"（见 SaveFile）。
        var batch = new FileBatch();
        foreach (var name in (r.Files ?? []).Keys) quests.SaveFile(name, batch);
        if (r.Locales is { Count: > 0 }) loc.SaveAll(r.Locales.Keys, batch);
        if (acceptedStamp != Stamp(ws)) return Results.Json(new { error = "stale" }, statusCode: 409);
        // 备份根写不进去（exe 在只读位置 / VISITAPI_EDITOR_BACKUPS 指错）或现役被占时 Commit 抛：原因要说出来，不能只剩一个无正文 500（10-29）
        try { batch.Commit(); }
        catch (Exception e) { Console.WriteLine($"[quests] 保存失败 / save failed: {e}"); return Results.Json(new { error = "write_fail", why = e.Message }, statusCode: 500); }

        var (fresh, freshLoc) = Load(ws);
        var (_, known) = AllTraders(ws, Spt(ws), fresh);
        return Results.Json(new
        {
            ok = true,
            stamp = Stamp(ws),
            // 文件可能刚被删掉一份，界面得跟着更新，否则下次保存还会给它送空对象
            files = fresh.Files.Keys.OrderBy(x => x, StringComparer.OrdinalIgnoreCase),
            issues = Validate(ws, fresh, freshLoc, known),
        });
    }

    /// <summary>校验顺带带上 .dlg 里 accept:/complete: 过的任务名单（章节子任务"接得到/交得掉"两条靠它）。
    /// 没有工作区或 .dlg 扫不动就传 null，那两条规则自动跳过。</summary>
    static List<Issue> Validate(Workspace ws, QuestStore quests, LocaleStore loc, IReadOnlySet<string> known)
    {
        IReadOnlySet<string>? acc = null, com = null;
        List<DlgLinks.DlgBadId> dlgBad = [];
        List<DlgLinks.DlgGate>? gates = null;
        if (ws.HasRoot || QuestImages.Registers(ws.QuestDb))
            try
            {
                var (links, trigs, _, bad) = DlgLinks.Scan(ws.Root);
                gates = DlgLinks.Gates(ws.Root);
                // .dlg 里写错的任务 id：游戏里查不到任何任务，而自动门控会顺手把那个选项藏起来，
                // 现象是"选项莫名其妙不出现"。这里报出来，别让人进游戏才发现。
                dlgBad = bad;
                // 触发点也是入口/出口：`trigger: … accept X` 和 `… finish X` 与对话选项等价，
                // 漏算的话，用触发点开场的剧本会被误判成"玩家接不到这条任务"
                var native = NativeDialogues.Scan(ws.QuestDb, ws.SptData);
                acc = links.Where(l => l.Action == "accept" || l.Action == "setstatus" && l.Status == 2).Select(l => l.QuestId)
                    .Concat(trigs.Where(t => t.Accept != null).Select(t => t.Accept!))
                    .Concat(native.Links.Where(l => l.Action == "AcceptQuest").Select(l => l.QuestId)).ToHashSet(StringComparer.Ordinal);
                com = links.Where(l => l.Action == "complete" || l.Action == "setstatus" && l.Status == 4).Select(l => l.QuestId)
                    .Concat(trigs.Where(t => t.Finish != null).Select(t => t.Finish!))
                    .Concat(native.Links.Where(l => l.Action == "FinishQuest").Select(l => l.QuestId)).ToHashSet(StringComparer.Ordinal);
            }
            catch { }
        // 原版任务 id 兜底 missing_prereq：没有 SPT 数据就传 null，那条规则自动降成提示
        var spt = Spt(ws);
        var areas = spt.Ok ? spt.Areas() : [];   // 设备表空着（没 SPT 文案）就传 null：扫不到 ≠ 不存在，别把每条 HideoutArea 都报成坏号
        var maps = spt.Ok ? spt.Exits().Select(e => e.Map).ToList() : [];   // 地图短 id 表（bad_transit_map 用），同一口径：空着就不查
        var ours = QuestImages.Registers(ws.QuestDb);
        var zoneData = QuestZones.Scan(ws.QuestDb);
        // 工作区里有 .dlg 的商人（文件名 = 商人 id）：unlockDialogue 对他们不管用，校验要点名
        var dlgTraders = ws.HasRoot ? DlgLinks.Files(ws.Root).Select(f => Path.GetFileNameWithoutExtension(f)!).ToHashSet(StringComparer.OrdinalIgnoreCase) : null;
        // 兄弟包（09-23）：同一模组别的包里的任务，插件会合起来加载——前置指过去不算「找不到」（并进原版 id 表），同 id 两边都有另报 dup_id_pack
        var siblings = PackSiblings.QuestIds(ws.QuestDb);
        var vanilla = spt.Ok ? spt.QuestIds() : null;
        var knownIds = vanilla == null || siblings.Count == 0 ? vanilla : new HashSet<string>(vanilla.Concat(siblings.Keys), StringComparer.OrdinalIgnoreCase);
        var issues = QuestValidator.Run(quests, loc, known, acc, com, dlgBad.Select(b => (b.File, b.Id)), knownIds, areas.Count > 0 ? areas : null, maps.Count > 0 ? maps : null, ours,
            ours ? zoneData.Zones : null, ours ? QuestZones.StockReferences(ws.SptData) : null, dlgTraders, siblings.Count > 0 ? siblings : null, gates);
        // db\locales 里 SPT 不认识的语言文件（zh.json / in.json…）：插件加载每条任务都报错，章节子任务借章节名那一步也断。
        // 只拿这台 SPT 真有的语言表比，没有 SPT 数据就不查（扫不到 ≠ 不存在）
        var langs = spt.Ok ? spt.GlobalLangs() : null;
        var locDir = Path.Combine(ws.QuestDb, "locales");
        if (langs is { Count: > 0 } && Directory.Exists(locDir))
            foreach (var f in Directory.GetFiles(locDir, "*.json"))
                if (!langs.Contains(Path.GetFileNameWithoutExtension(f))) issues.Add(new Issue("err", "", "bad_locale_file", [Path.GetFileName(f)]));
        issues.AddRange(zoneData.Broken.Select(b => new Issue("warn", "", "zone_file_broken", [b.Key, b.Value])));
        issues.AddRange(NativeDialogues.Scan(ws.QuestDb, ws.SptData).Broken.Select(b => new Issue("warn", "", "native_dialogue_broken", [b.Key, b.Value])));
        return issues;
    }

    public sealed record ZoneReq(string? Id, string? Map, double X, double Y, double Z, double Sx, double Sy, double Sz);

    public sealed record SaveReq(
        string? Stamp,
        bool Force,
        Dictionary<string, JsonObject>? Files,
        Dictionary<string, JsonObject>? Locales,
        Dictionary<string, JsonObject>? BaseFiles = null,
        Dictionary<string, JsonObject>? BaseLocales = null);
}
