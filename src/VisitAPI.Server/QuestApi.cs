using System.Text.Json.Nodes;
using VisitAPI.Quests;

namespace VisitAPI.Server;

/// 任务相关的接口。用的是任务库 QuestDb 那个根（.dlg 在工作区 ws.Root，两个根别搞混，见 Workspace）；令牌闸门和路径牢笼沿用 FileApi 那一套。
public static class QuestApi
{
    /// savageRole 的取值表要扫 5.8MB 的原版任务文件，扫一次就按文件路径记住。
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

    /// SPT 自带 + 自定义（mod 的 db\traders / .dlg 的 trader 行 / 现有任务里用过的）。
    /// 只列自带的话，用了自定义商人的作者在界面上只能看到"未知商人"，连改都改不了。
    /// source 一并带出去，界面要靠它提醒"这个不一定是真商人"。
    static (object[] List, HashSet<string> Known) AllTraders(Workspace ws, SptData spt, QuestStore quests)
    {
        var sptList = spt.Ok ? spt.Traders() : [];
        var sptIds = sptList.Select(t => t.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var used = quests.All().Select(x => ReadOnlyJson.Str(x.Quest, "traderId")).Where(s => s.Length > 0);
        var custom = CustomTraders.Scan(ws.EftRoot, ws.Root, used, sptIds);

        var list = sptList.Select(object (t) => new { id = t.Id, zh = t.Zh, en = t.En, source = "spt", from = "" })
            .Concat(custom.Select(object (c) => new
            {
                id = c.Id,
                zh = c.Zh.Length > 0 ? c.Zh : c.Id[..Math.Min(8, c.Id.Length)],
                en = c.En.Length > 0 ? c.En : c.Id[..Math.Min(8, c.Id.Length)],
                source = c.Source, from = c.From,
            })).ToArray();

        // "确实找得到"的 = SPT 自带 + mod 注册的 + 作者手动确认过的。
        // 最后那一类不能少：给还没装 / 还没适配当前 SPT 版本的商人 mod 写任务是正常作法，
        // 光凭"这台机器上扫不到"就一直报警，只会把作者训练成无视所有警告。
        var known = new HashSet<string>(sptIds, StringComparer.OrdinalIgnoreCase);
        foreach (var c in custom.Where(x => x.Source == "mod")) known.Add(c.Id);
        foreach (var t in ws.KnownTraders) known.Add(t);
        return (list, known);
    }

    /// 按接口分几组挂（照 FileApi.Map 的样子）。
    public static void Map(WebApplication app, Workspace ws)
    {
        MapRoots(app, ws);
        MapImages(app, ws);
        MapLibrary(app, ws);
        MapLookups(app, ws);
        MapLinks(app, ws);
    }

    /// 任务库放在哪（列候选、换库），和「这个商人我认识」。
    static void MapRoots(WebApplication app, Workspace ws)
    {
        // 任务库放哪由作者定：列出这台机器上能放的地方，界面拿去让他挑。
        // isPack：当前任务库是不是内容包（有 pack.json）—— 判法同保存即编译（ScriptBuild.Run 的 no_pack），不是的话剧本不会编进去；
        // 介绍页据此说「已选、但不是内容包（不会编译）」
        app.MapGet("/api/quests/roots", () => Results.Json(new
        {
            eft = ws.EftRoot,
            current = ws.QuestDb,
            isPack = ws.HasQuestDb && File.Exists(Path.Combine(ws.QuestDb, VisitAPI.Packs.PackLayout.PackJson)),
            found = ws.ScanQuestRoots().Select(x => new { path = x.Path, mod = x.Mod, hasQuests = x.HasQuests }),
        }));

        app.MapPost("/api/quests/root", (FileApi.RootReq r) =>
            ws.SetQuestDb(r.Path)
                ? Results.Json(new { ok = true, dir = ws.QuestDb })
                : Results.BadRequest(new { error = "bad_dir", path = r.Path }));

        // "这个商人我认识"：给还没装 / 还没适配的商人 mod 留的出口，标记后不再报 unknown_trader。
        // 回包直接带上重跑的校验（issues，和 GET /api/quests 里的同形状）：网页不用为了它再把整个任务库下一遍
        app.MapPost("/api/quests/trader-ok", (AckReq r) =>
        {
            if (!QuestValidator.IsMongoId(r.Id)) return Results.BadRequest(new { error = "bad_id", id = r.Id });
            ws.AckTrader(r.Id, r.On);
            return Results.Json(new { ok = true, known = ws.KnownTraders, issues = ws.HasQuestDb ? Issues(ws) : [] });
        });
    }

    /// 任务图：两个来源的清单，和缩略图本体。
    static void MapImages(WebApplication app, Workspace ws)
    {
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

        // 缩略图的字节。⚠️ 不能挂在 /api 下面：那道闸门要 X-Token 头，而 <img src> 发不了自定义头，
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
    }

    /// 任务库本身：列（连同校验）、存，章节页「加一步：去某地踩点」加区域。
    static void MapLibrary(WebApplication app, Workspace ws)
    {
        app.MapGet("/api/quests", () => List(ws));
        app.MapPost("/api/quests", (SaveReq r) => Save(ws, r));

        // 章节「加一步：去某地踩点」：往任务库的 zones 文件追加一个到达区域（QuestZones.Add：只在文末插一段，别的原样），回最新的区域表
        app.MapPost("/api/quests/zone", (ZoneReq r) =>
            !ws.HasQuestDb ? Results.BadRequest(new { error = "no_quest_db" })
            : QuestZones.Add(ws.QuestDb, r.Id ?? "", r.Map ?? "", [r.X, r.Y, r.Z], [r.Sx, r.Sy, r.Sz]) is { } err ? Results.BadRequest(new { error = err })
            : Results.Json(new { ok = true, zones = QuestZones.Scan(ws.QuestDb).Zones }));
    }

    /// 选择器要的两张大表：物品、savageRole。
    static void MapLookups(WebApplication app, Workspace ws)
    {
        // 物品表单独一条：4000 多件，几百 KB，不该跟着每次列任务一起来回搬
        app.MapGet("/api/quests/items", () => Items(ws));
        app.MapGet("/api/quests/roles", () => Roles(ws));
    }

    /// 任务 ↔ 对话。.dlg 住在工作区（ws.Root），任务住在 QuestDb，是两个根，别搞混。
    static void MapLinks(WebApplication app, Workspace ws)
    {
        app.MapGet("/api/quests/links", () => Links(ws));
        app.MapPost("/api/quests/link", (LinkReq r) => Link(ws, r));
    }

    /// GET /api/quests：整个任务库，连同界面要的各张表（商人、地图、设备、撤离点、区域、BOT 击杀组）和校验结果。
    static IResult List(Workspace ws)
    {
        if (!ws.HasQuestDb) return Results.Json(new { ok = false, dir = ws.QuestDb });
        var stamp = Stamp(ws);
        var (quests, loc) = Load(ws);
        if (stamp != Stamp(ws)) return Results.Json(new { error = "stale" }, statusCode: 409);
        var spt = ws.Spt();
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
            /* 模组 BOT 击杀组：装了 BlackDivision 才有；高级参数「目标角色」和目标行的组名用。
               再接上模组自己登记的自定义兵种（每个一组、BOSS、显示全名，见 ModBotGroups.Custom） */
            botGroups = ModBotGroups.Scan(ws.EftRoot).Concat(ModBotGroups.Custom(ws.EftRoot)).ToArray(),
            issues = Validate(ws, quests, loc, known),
        });
    }

    /// GET /api/quests/items：原版物品表，模组离线注册的物品接在后面。
    static IResult Items(Workspace ws)
    {
        var spt = ws.Spt();
        var (cats, items) = spt.Ok ? spt.Handbook() : (new List<CatRow>(), new List<ItemRow>());
        // 模组离线注册的物品接在原版表后面（WTT CustomItems 约定，见 ModItems），带 mod 字段；已在原版表里的 id 不重复列。
        // 中英名缺一边就拿另一边顶：选择器两列都得有字，别露 24 位 hex
        var known = items.Select(i => i.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var mod = ModItems.Scan(ws.EftRoot).Where(m => known.Add(m.Id))
            .Select(object (m) => new { id = m.Id, cat = m.Cat, zh = m.Zh.Length > 0 ? m.Zh : m.En, en = m.En.Length > 0 ? m.En : m.Zh, price = m.Price, mod = m.Mod });
        var rows = items.Select(object (i) => i).Concat(mod).ToArray();
        return Results.Json(new { ok = spt.Ok || rows.Length > 0, cats, items = rows });
    }

    /// GET /api/quests/roles：Kills 目标的 savageRole 选项。从原版任务里提取而不是列 bots\types 目录 ——
    /// 任务里写的是 WildSpawnType 的大小写（bossKilla），目录名全小写（bosskilla），
    /// 照目录列会让作者写出对不上号的值；取值会随 SPT 版本加新角色，硬编码会过期。
    static IResult Roles(Workspace ws)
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
    }

    /// GET /api/quests/links：每份剧本的选项、触发点挂了哪些任务，「挂到哪个选项」两步选择器要的节点表，原版对话；整个工作区 .dlg 的指纹当快照。
    static IResult Links(Workspace ws)
    {
        if (!ws.HasRoot && !QuestImages.Registers(ws.QuestDb)) return Results.Json(new { ok = false });
        var native = NativeDialogues.Scan(ws.QuestDb, ws.SptData);
        var stamp = ws.HasRoot ? FileStamp.Files(ws.Root, DlgLinks.Files(ws.Root)) : null;
        var (links, trigs, broken, _, _) = DlgLinks.Scan(ws.Root);
        var nodes = Nodes(ws.Root);
        if (ws.HasRoot && stamp != FileStamp.Files(ws.Root, DlgLinks.Files(ws.Root)))
            return Results.Json(new { error = "stale" }, statusCode: 409);
        return Results.Json(new
        {
            ok = true,
            links, triggers = trigs, broken,
            nodes, stamp, canAttach = ws.HasRoot, native,
        });
    }

    /// POST /api/quests/link：在某份剧本的某条选项上挂上 / 摘掉一个任务（改的是 .dlg，见 DlgLinks.Apply）。
    static IResult Link(Workspace ws, LinkReq r)
    {
        if (!ws.HasRoot) return Results.BadRequest(new { error = "no_workspace" });
        // 文件名走 SafeName 牢笼：.dlg 只在工作区根下，不该出现路径（含 C:x.dlg 这种盘符相对路径）。
        // 名字要是 24 位十六进制（和编译挑剧本、DlgLinks.Files 同一个口径），不然编译不编的剧本也能挂
        if (!SafeName.Ok(r.File) || !r.File.EndsWith(".dlg", StringComparison.OrdinalIgnoreCase)
            || !VisitAPI.Script.ScriptSave.Hex24.IsMatch(Path.GetFileNameWithoutExtension(r.File)))
            return Results.BadRequest(new { error = "bad_name", name = r.File });
        // 快照必须是 /api/quests/links 刚给的那份（整个工作区的 .dlg 指纹）：别处改过任何一份就先刷新再挂，别拿旧选项序号往错的行上写。
        // 先验请求形状再验快照：坏请求不管快照新旧都是 400
        if (r.Stamp == null || r.Stamp != FileStamp.Files(ws.Root, DlgLinks.Files(ws.Root)))
            return Results.Json(new { error = "stale" }, statusCode: 409);
        // 解析失败（作者手写坏的 .dlg）不许 500：兄弟调用 Scan 有 broken 机制，这里同口径回一句
        string? err, why;
        // 带上选中的任务库：挂上之前拿它的任务试编这一行，挂上后这一行编译会多报错就不挂，回编译器那句话
        try { err = DlgLinks.Apply(ws.Root, r.File, r.Node, r.Opt, r.Action, r.QuestId, r.Add, FileApi.QuestNames(ws), ws.HasQuestDb ? ws.QuestDb : null, out why); }
        catch (Exception e) { return Results.BadRequest(new { error = "broken_file", name = r.File, why = e.Message }); }
        if (err != null) return Results.BadRequest(new { error = err, why });
        // 挂好了只回一声 ok：网页接着自己重拉 GET /api/quests/links（两步选择器要的节点表也在那里），这里不再把整个工作区重扫一遍
        return Results.Json(new { ok = true });
    }

    /// 每个 .dlg 的节点和选项，给"挂到哪个选项"那个两步选择器用。
    /// 读不动的文件跳过就好：兄弟调用 DlgLinks.Scan 已经把它记进 broken
    /// 并随同一个回包送给界面了。这里再抛一次的话，一份坏文件就能让整页挂接 500 ——
    /// 而那正是 broken 那套机制要避免的。
    static object Nodes(string dlgDir) =>
        DlgLinks.Files(dlgDir).Select(p =>
        {
            VisitAPI.Script.SDoc t;
            try { t = VisitAPI.Script.ScriptFiles.Load(p); }
            catch { return null; }
            if (t.Old) return null;
            return (object)new
            {
                file = Path.GetFileName(p),
                nodes = t.Nodes.Where(n => n.Opts.Count > 0).Select(n => new
                {
                    name = n.Name,
                    opts = n.Opts.Select(o => new { text = o.T, acts = VisitAPI.Script.ScriptLines.Acts(o).Select(a => a.Kind).Distinct().ToArray() }),
                }),
            };
        }).Where(x => x != null).ToArray();

    public sealed record LinkReq(string File, string Node, int Opt, string Action, string QuestId, bool Add, string? Stamp = null);
    /// 「这个商人我认识」的请求体。Id 可能缺（手造的请求）：IsMongoId 拦成 400 bad_id。
    public sealed record AckReq(string? Id, bool On);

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

    /// 盘上这批文件的"指纹"：文件名 + 修改时间。
    /// 编辑器开着的时候有人在外面改了同一批文件（手改、装 mod、另一个编辑器窗口），
    /// 保存就会把人家的改动整个盖掉 —— 拿它做一次乐观锁，对不上就先问一句。
    static string Stamp(Workspace ws)
    {
        var quests = Path.Combine(ws.QuestDb, "quests");
        var locales = Path.Combine(ws.QuestDb, "locales");
        // quests\ 里编出来的启动器（24 位商人 id_starter.json）不算：它不是任务页的东西（QuestStore 也不读它），对话页存一次、开章触发点一改它就重写，
        // 算进来任务页下一次保存就莫名其妙 409。作者自己起名的 xxx_starter.json 是普通任务文件，照算
        var files = (Directory.Exists(quests) ? Directory.GetFiles(quests, "*.json").Where(f => !VisitAPI.Script.ScriptBuild.IsStarter(f)) : [])
            .Concat(Directory.Exists(locales) ? Directory.GetFiles(locales, "*.json") : []);
        return FileStamp.Files(ws.QuestDb, files);
    }

    /// POST /api/quests：先验请求（Precheck）和盘上能不能写，再把这次送来的任务文件、文案合进去（还没落盘），
    /// 最后一个 FileBatch 一起落盘（一起成功或一起退回），回新的快照和重跑的校验。
    static IResult Save(Workspace ws, SaveReq r)
    {
        if (Precheck(ws, r, out var acceptedStamp) is { } refused) return refused;
        var (quests, loc) = Load(ws);
        // 文案文件读不动的时候不许写：拿空对象覆盖等于把作者整份文案清空
        if (loc.Broken.Count > 0)
            return Results.BadRequest(new { error = "broken_locale", langs = loc.Broken.Keys });
        // 盘上同一个 id 在两份文件里（dup_id）时不许保存：前端按 owner 只把它装进一份，
        // 另一份收到去掉它的内容甚至 {} → 那份文件被删。要在应用请求之前按盘上状态判，判晚了就看不见了
        var dup = quests.All().GroupBy(x => x.Id, StringComparer.OrdinalIgnoreCase).FirstOrDefault(g => g.Count() > 1);
        if (dup != null) return Results.BadRequest(new { error = "dup_id", id = dup.Key });
        if (ApplyFiles(ws, quests, r) is { } bad) return bad;
        ApplyLocales(loc, r);

        // 只写这次送来的文件。盘上有、但请求里没有的文件不动 ——
        // 删任务不能靠"没发过来"来推断，界面要明确送一个空对象表示"这份文件空了"（见 SaveFile）。
        var batch = new FileBatch();
        foreach (var name in (r.Files ?? []).Keys) quests.SaveFile(name, batch);
        if (r.Locales is { Count: > 0 }) loc.SaveAll(r.Locales.Keys, batch);
        if (acceptedStamp != Stamp(ws)) return Results.Json(new { error = "stale" }, statusCode: 409);
        if (SaveSteps.Commit(batch, "quests") is { } failed) return failed;
        return Reply(ws);
    }

    /// 存盘前先验请求本身：选了任务库、文件名合规、快照对得上（SaveSteps.StaleCheck，acceptedStamp 是这次认的那份）。
    static IResult? Precheck(Workspace ws, SaveReq r, out string acceptedStamp)
    {
        acceptedStamp = "";
        if (!ws.HasQuestDb) return Results.BadRequest(new { error = "no_quest_db", dir = ws.QuestDb });
        // 文件名走 SafeName 牢笼（不带目录、不许 ..、不许盘符相对路径 / ADS / 尾点）。先验请求形状再验快照：文件名不合规的请求不管快照新旧都是 400。
        // 「24 位商人 id_starter.json」是编译器的名字（启动器）：任务库读取不认它，写进去就再也看不见、下次编译还可能把它删掉 —— 一并拒。
        // 只拒这个样子，作者自己起名的 xxx_starter.json 照常存
        foreach (var name in (r.Files ?? []).Keys)
            if (!SafeName.Ok(name) || !name.EndsWith(".json", StringComparison.OrdinalIgnoreCase) || VisitAPI.Script.ScriptBuild.IsStarter(name))
                return Results.BadRequest(new { error = "bad_name", name });
        return SaveSteps.StaleCheck(r.Stamp, r.Force, ws.QuestDb, () => Stamp(ws), out acceptedStamp);
    }

    /// 这次送来的任务文件逐份合进 quests（还没落盘）；有一份收不了就回那一句 400，一份都不写。
    static IResult? ApplyFiles(Workspace ws, QuestStore quests, SaveReq r)
    {
        foreach (var (name, content) in r.Files ?? [])
        {
            if (quests.Broken.ContainsKey(name)) return Results.BadRequest(new { error = "broken_file", name });
            if (SaveSteps.CaseClash(name, quests.Files.Keys, (r.Files ?? []).Keys) is { } clash) return clash;
            if (ws.ResolveQuest(Path.Combine("quests", name)) == null)
                return Results.BadRequest(new { error = "bad_name", name });
            // 没带基线（拿不来合并）时：盘上那份里不是对象的条目（`"abc": 5` 这种，页面收不到、也就送不回来，见 Flatten）照抄回去，不然一存就丢了
            if ((r.BaseFiles == null || !r.BaseFiles.ContainsKey(name)) && quests.Files.TryGetValue(name, out var old))
                foreach (var (key, item) in old.Where(p => p.Value is not JsonObject && !content.ContainsKey(p.Key)))
                    content[key] = item?.DeepClone();
            quests.Files[name] = SaveSteps.MergeBase(name, content, r.BaseFiles, quests.Files);
        }
        return null;
    }

    /// 这次送来的文案合进 loc（还没落盘）：认识的语言（LocaleStore.Known）和库里已有的（jp / ru…）都收，库里还没有的就当新文件。
    /// 带了基线就和盘上那份合并（盘上没有就和空表合并）。
    static void ApplyLocales(LocaleStore loc, SaveReq r)
    {
        foreach (var (lang, content) in r.Locales ?? [])
            if (LocaleStore.Known.Contains(lang) || loc.Langs.ContainsKey(lang))
            {
                var value = r.BaseLocales?.TryGetValue(lang, out var baseline) == true
                    ? (JsonObject)JsonPreserve.Merge(loc.Langs.TryGetValue(lang, out var live) ? live : new JsonObject(), baseline, content)! : content;
                JsonPreserve.Parse(value.ToJsonString());
                loc.Langs[lang] = value;
            }
    }

    /// 从盘上重读一遍任务库、跑一遍校验（「这个商人我认识」的回包用；存盘的回包见 Reply）。
    static List<Issue> Issues(Workspace ws)
    {
        var (q, loc) = Load(ws);
        return Validate(ws, q, loc, AllTraders(ws, ws.Spt(), q).Known);
    }

    /// 存好之后回的：新快照、文件表、重跑的校验（从盘上重读一遍算）。
    static IResult Reply(Workspace ws)
    {
        var (fresh, freshLoc) = Load(ws);
        var (_, known) = AllTraders(ws, ws.Spt(), fresh);
        return Results.Json(new
        {
            ok = true,
            stamp = Stamp(ws),
            // 文件可能刚被删掉一份，界面得跟着更新，否则下次保存还会给它送空对象
            files = fresh.Files.Keys.OrderBy(x => x, StringComparer.OrdinalIgnoreCase),
            issues = Validate(ws, fresh, freshLoc, known),
        });
    }

    /// 校验。规则在 QuestValidator，这里只把它要的几样备齐：剧本和原版对话里接 / 交过的任务（DlgSets）、SPT 的设备表 /
    /// 地图表 / 原版任务、区域、兄弟包、编出来的启动器…；最后补上任务库自己的几样（LibraryIssues）。
    static List<Issue> Validate(Workspace ws, QuestStore quests, LocaleStore loc, IReadOnlySet<string> known)
    {
        // 这两样下面各要用两回，各算一次就够
        var ours = QuestImages.Registers(ws.QuestDb);
        var native = NativeDialogues.Scan(ws.QuestDb, ws.SptData);
        var (acc, com, dlgBad, gates, dlgBroken) = DlgSets(ws, ours, native);
        // 原版任务 id 兜底 missing_prereq：没有 SPT 数据就传 null，那条规则自动降成提示
        var spt = ws.Spt();
        var areas = spt.Ok ? spt.Areas() : [];   // 设备表空着（没 SPT 文案）就传 null：扫不到 ≠ 不存在，别把每条 HideoutArea 都报成坏号
        var maps = spt.Ok ? spt.Exits().Select(e => e.Map).ToList() : [];   // 地图短 id 表（bad_transit_map 用），同一口径：空着就不查
        var zoneData = QuestZones.Scan(ws.QuestDb);
        // 工作区里有 .dlg 的商人（文件名 = 商人 id）：unlockDialogue 对他们不管用，校验要点名。加话剧本（addon）不算：它嵌在原版商人入口页上，没有「访问」按钮
        var dlgTraders = ws.HasRoot ? DlgLinks.Files(ws.Root).Where(f => !AddonScript(f)).Select(f => Path.GetFileNameWithoutExtension(f)!).ToHashSet(StringComparer.OrdinalIgnoreCase) : null;
        // 兄弟包：同一模组别的包里的任务，服务端会合起来加载——前置指过去不算「找不到」，同 id 两边都有报 dup_id_pack；不并进原版 id 表（不是「和游戏数据重复」）
        var siblings = PackSiblings.QuestIds(ws.QuestDb);
        var vanilla = spt.Ok ? spt.QuestIds() : null;
        var issues = QuestValidator.Run(quests, loc, known,
            dlgAccept: acc, dlgComplete: com, dlgBadIds: dlgBad.Select(b => (b.File, b.Id)), vanillaQuests: vanilla,
            areas: areas.Count > 0 ? areas : null, transitMaps: maps.Count > 0 ? maps : null, visitApiDb: ours,
            zones: ours ? zoneData.Zones : null, stockZones: ours ? QuestZones.StockReferences(ws.SptData) : null,
            dlgTraders: dlgTraders, siblingQuests: siblings.Count > 0 ? siblings : null, dlgGates: gates, starterIds: quests.StarterIds);
        issues.AddRange(LibraryIssues(ws, spt, ours, zoneData, native, dlgBroken));
        return issues;
    }

    /// 这份剧本是不是加话剧本（文件头 addon）；读不动的当不是（读不动的另有 dlg_unreadable 点名）。
    static bool AddonScript(string path)
    {
        try { return VisitAPI.Script.ScriptFiles.IsAddon(path); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
    }

    /// 任务库自己的几样（不挂在哪条任务上）：选中的是老布局 db\（VisitAPI 5.0 只读 packs\<包>，这里改的任务游戏里不会出现；Registers 本身别动，区域 / 原生对话的规则也看它）、
    /// 内容包里游戏不读的图（老名字的文件夹、.bmp）、不认识的语言文件、坏的区域文件、坏的原版对话文件、读不动的剧本（4.1 旧写法、解析出错：
    /// 不报的话它里面接 / 交的任务都没算进名单，「玩家接不到 / 交不掉」之类会报，作者看不出真正的原因）。
    /// 码各写一句字面量：test-i18n 靠扫 `new Issue(…, "码"` 认活文案（同 CheckGates）。
    static IEnumerable<Issue> LibraryIssues(Workspace ws, SptData spt, bool ours, QuestZoneCatalog zoneData, NativeDialogueReport native, Dictionary<string, string> dlgBroken)
    {
        if (ours && !QuestImages.IsPack(ws.QuestDb)) yield return new Issue("warn", "", "old_db_layout", []);
        if (QuestImages.PackStray(ws.QuestDb) is { Count: > 0 } stray) yield return new Issue("warn", "", "pack_old_images", [string.Join(", ", stray)]);
        foreach (var i in LocaleFileIssues(ws, spt)) yield return i;
        foreach (var b in zoneData.Broken) yield return new Issue("warn", "", "zone_file_broken", [b.Key, b.Value]);
        foreach (var b in native.Broken) yield return new Issue("warn", "", "native_dialogue_broken", [b.Key, b.Value]);
        foreach (var (file, why) in dlgBroken.OrderBy(b => b.Key, StringComparer.OrdinalIgnoreCase))
            yield return why == "old_syntax" ? new Issue("warn", "", "dlg_old_syntax", [file]) : new Issue("warn", "", "dlg_unreadable", [file, why]);
    }

    /// 剧本（.dlg 的选项、触发点）和原版对话里接过 / 交过的任务（Acc / Com：章节子任务"接得到 / 交得掉"两条靠它）、.dlg 里写错的任务 id、
    /// 「仅当某任务处于某状态」的门、读不动的剧本（Broken：文件名 → 原因，old_syntax = 4.1 旧写法）。
    /// 没有工作区（任务库也不是 VisitAPI 自己的）就不扫；.dlg 扫不动就到哪算哪，没算出来的是 null，那几条规则自动跳过。
    static (IReadOnlySet<string>? Acc, IReadOnlySet<string>? Com, List<DlgLinks.DlgBadId> Bad, List<DlgLinks.DlgGate>? Gates, Dictionary<string, string> Broken)
        DlgSets(Workspace ws, bool ours, NativeDialogueReport native)
    {
        IReadOnlySet<string>? acc = null, com = null;
        List<DlgLinks.DlgBadId> bad = [];
        List<DlgLinks.DlgGate>? gates = null;
        Dictionary<string, string> broken = [];
        if (!ws.HasRoot && !ours) return (acc, com, bad, gates, broken);
        try
        {
            // 门和挂接同一遍读出来。bad = .dlg 里写错的任务 id：游戏里查不到任何任务，而自动门控会顺手把那个选项藏起来，
            // 现象是"选项莫名其妙不出现"。这里报出来，别让人进游戏才发现。
            (var links, var trigs, broken, bad, gates) = DlgLinks.Scan(ws.Root);
            // 触发点也是入口 / 出口：`-> accept X`（进图开始章节 `-> start X` 也算）和 `-> finish X` 与对话选项等价，
            // 漏算的话，用触发点开场的剧本会被误判成"玩家接不到这条任务"
            acc = links.Where(l => l.Action == "accept" || l.Action == "setstatus" && l.Status == 2).Select(l => l.QuestId)
                .Concat(trigs.Where(t => t.Accept != null).Select(t => t.Accept!))
                .Concat(native.Links.Where(l => l.Action == "AcceptQuest").Select(l => l.QuestId)).ToHashSet(StringComparer.Ordinal);
            com = links.Where(l => l.Action == "complete" || l.Action == "setstatus" && l.Status == 4).Select(l => l.QuestId)
                .Concat(trigs.Where(t => t.Finish != null).Select(t => t.Finish!))
                .Concat(native.Links.Where(l => l.Action == "FinishQuest").Select(l => l.QuestId)).ToHashSet(StringComparer.Ordinal);
        }
        catch { }
        return (acc, com, bad, gates, broken);
    }

    /// db\locales 里 SPT 不认识的语言文件（zh.json / in.json…）：插件加载每条任务都报错，章节子任务借章节名那一步也断。
    /// 只拿这台 SPT 真有的语言表比，没有 SPT 数据就不查（扫不到 ≠ 不存在）
    static IEnumerable<Issue> LocaleFileIssues(Workspace ws, SptData spt)
    {
        var langs = spt.Ok ? spt.GlobalLangs() : null;
        var locDir = Path.Combine(ws.QuestDb, "locales");
        if (langs is not { Count: > 0 } || !Directory.Exists(locDir)) return [];
        return Directory.GetFiles(locDir, "*.json").Where(f => !langs.Contains(Path.GetFileNameWithoutExtension(f)))
            .Select(f => new Issue("err", "", "bad_locale_file", [Path.GetFileName(f)]));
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
