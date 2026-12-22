using System.Text.Json.Nodes;
using static VisitAPI.Quests.ReadOnlyJson;   // Str(对象, 键)：取字符串字段，取不到给空串（全项目共用那一份，见 ReadOnlyJson）

namespace VisitAPI.Quests;

/// 一条校验结果：只给码和参数，人话在界面的中英表里（这样才翻得动）。
public sealed record Issue(string Level, string QuestId, string Code, string[] Args);

/// 任务库校验：规则只住在后台，不在网页里再写一遍（两份会不同步）。
/// 报出来的先后就是界面列的先后：一条一条任务查（每条里的先后见 CheckQuest），再查剧本里的门、文件，最后查身份和成环。
public static partial class QuestValidator
{
    /// SPT 的 QuestTypeEnum（反编译 SPTarkov.Server.Core.dll 得到），去掉 Arena 那三个。
    public static readonly string[] Types =
        ["PickUp","Elimination","Discover","Completion","Exploration","Levelling",
         "Experience","Standing","Loyalty","Merchant","Skill","Multi","WeaponAssembly"];

    /// 校验整个任务库。dlgAccept = 剧本里会接下任务的地方挂过的任务 id（选项的 accept / 改到「进行中」、触发点的 accept / start、原生对话的接取），
    /// null = 没扫到工作区、相关规则跳过（宁可漏报不误报）；dlgComplete 同上、会交掉任务的；dlgBadIds = .dlg 里引用不到任何任务的 id（文件, id）；
    /// vanillaQuests = 原版任务 id（null = 没有 SPT 数据，「前置不存在」降成提示）；siblingQuests = 同一模组别的包里的任务 id → 包名（前置 / startAfter 指过去算找得到，同 id 报 dup_id_pack，不算「和游戏数据重复」）；
    /// starterIds = 编译器编出来的启动器任务 id（不进任务列表，但前置 / startAfter 指着它算找得到）。
    public static List<Issue> Run(QuestStore quests, LocaleStore loc, IReadOnlySet<string> knownTraders,
                                  IReadOnlySet<string>? dlgAccept = null, IReadOnlySet<string>? dlgComplete = null,
                                  IEnumerable<(string File, string Id)>? dlgBadIds = null, IReadOnlySet<string>? vanillaQuests = null,
                                  IReadOnlyList<AreaRow>? areas = null, IReadOnlyCollection<string>? transitMaps = null,
                                  bool visitApiDb = false, IReadOnlyList<QuestZone>? zones = null, IReadOnlySet<string>? stockZones = null,
                                  IReadOnlySet<string>? dlgTraders = null, IReadOnlyDictionary<string, string>? siblingQuests = null,
                                  IReadOnlyList<DlgLinks.DlgGate>? dlgGates = null, IEnumerable<string>? starterIds = null)
    {
        var lib = new Lib(quests.All().ToList(), loc, knownTraders, starterIds ?? [])
        {
            DlgAccept = dlgAccept, DlgComplete = dlgComplete, Vanilla = vanillaQuests, Areas = areas, TransitMaps = transitMaps,
            VisitApiDb = visitApiDb, Zones = zones, StockZones = stockZones, DlgTraders = dlgTraders, Siblings = siblingQuests,
        };
        var out_ = new List<Issue>();
        foreach (var (id, _, q) in lib.All) CheckQuest(lib, id, q, out_);
        // .dlg 里写错的任务 id：游戏里查不到任何任务，自动门控会顺手把那个选项藏起来（现象是选项莫名其妙不出现）
        foreach (var (file, id) in (dlgBadIds ?? []).Distinct())
            out_.Add(new Issue("err", "", "dlg_bad_qid", [file, id]));
        CheckGates(dlgGates, lib.ById, out_);
        CheckFiles(quests, loc, lib.All, out_);
        IdentityAndCycles(lib.All, vanillaQuests, out_);
        return out_;
    }

    /// 这次校验的全部材料：调用方给的参数，加上进循环前建好的索引（id → 任务、哪些是章节、章节的子任务）；每条任务的检查都从这里取。
    sealed class Lib
    {
        public readonly List<(string Id, string File, JsonObject Quest)> All;
        public readonly LocaleStore Loc;
        public readonly IReadOnlySet<string> KnownTraders;
        public IReadOnlySet<string>? DlgAccept, DlgComplete, Vanilla, StockZones, DlgTraders;
        public IReadOnlyList<AreaRow>? Areas;
        public IReadOnlyCollection<string>? TransitMaps;
        public IReadOnlyList<QuestZone>? Zones;
        public IReadOnlyDictionary<string, string>? Siblings;
        public bool VisitApiDb;

        /// 库里查得到的任务 id（不分大小写）：库里的任务，加上编出来的启动器（不进任务列表、但确实在）；只给「前置 / startAfter 指的任务在不在」用。
        public readonly HashSet<string> Ids;
        /// id → 任务。⚠️ 用 GroupBy 建：All 允许重复 id（那是 dup_id 那条规则的活），直接 ToDictionary 会抛。
        public readonly Dictionary<string, JsonObject> ById;
        /// 章节（visitapi.chapter），和所有章节的子任务 id。
        public readonly List<(string Id, string File, JsonObject Quest)> Chapters;
        public readonly HashSet<string> SubIds;
        /// 开了 mailRewardsOnly 的章节和它的子任务：只在信里有物品附件时才寄（没附件的完成信寄不出去，上面的占位字没人看得到）
        public readonly HashSet<string> QuietMail;

        public Lib(List<(string Id, string File, JsonObject Quest)> all, LocaleStore loc, IReadOnlySet<string> knownTraders, IEnumerable<string> starters)
        {
            All = all; Loc = loc; KnownTraders = knownTraders;
            Ids = all.Select(x => x.Id).Concat(starters).ToHashSet(StringComparer.OrdinalIgnoreCase);
            ById = all.GroupBy(x => x.Id, StringComparer.OrdinalIgnoreCase)
                      .ToDictionary(g => g.Key, g => g.First().Quest, StringComparer.OrdinalIgnoreCase);
            Chapters = all.Where(x => Bool(x.Quest["visitapi"] as JsonObject, "chapter")).ToList();
            SubIds = Chapters.SelectMany(x => QuestRefs(Conds(x.Quest, "AvailableForFinish"))).ToHashSet(StringComparer.OrdinalIgnoreCase);
            QuietMail = Chapters.Where(c => Bool(c.Quest["visitapi"] as JsonObject, "mailRewardsOnly"))
                .SelectMany(c => QuestRefs(Conds(c.Quest, "AvailableForFinish")).Append(c.Id)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        }

        /// 这条子任务归哪一章（可能被多章引用，都算）。
        public IEnumerable<string> ChapterOf(string subId) => Chapters
            .Where(c => QuestRefs(Conds(c.Quest, "AvailableForFinish")).Any(t => t.Equals(subId, StringComparison.OrdinalIgnoreCase)))
            .Select(c => c.Id);

        /// 同一章里的兄弟子任务（被多章引用就都算）。
        public IEnumerable<string> SiblingsOf(string subId) => Chapters
            .Where(c => QuestRefs(Conds(c.Quest, "AvailableForFinish")).Contains(subId, StringComparer.OrdinalIgnoreCase))
            .SelectMany(c => QuestRefs(Conds(c.Quest, "AvailableForFinish")))
            .Where(t => !t.Equals(subId, StringComparison.OrdinalIgnoreCase));

        /// 顺着 startAfter 往前走一步（可以是一组，见 Afters）；成环检测唯一的读点。
        public List<string> AftersOf(string qid) => ById.TryGetValue(qid, out var x) ? Afters(x["visitapi"] as JsonObject) : [];

        /// 库外找得到这条任务：原版任务，或同一模组别的包里的（服务端合起来加载）；没有原版表（没 SPT 数据）一律不算。
        public bool KnownOutside(string qid) => Vanilla != null && (Vanilla.Contains(qid) || Siblings?.ContainsKey(qid) == true);
    }

    /// 一条任务的全部规则。报的先后就是界面列的先后，别打乱：基本项 → 章节和剧情标记 → 前置阶梯 / startAfter →
    /// 日记 → 藏身处设备 / 转图 → 日记挂的物品 → 商人名单 → 顺序 / 相关物品 → 文案和商人 → 前置存不存在。
    static void CheckQuest(Lib lib, string id, JsonObject q, List<Issue> out_)
    {
        void Err(string code, params string[] a) => out_.Add(new Issue("err", id, code, a));
        void Warn(string code, params string[] a) => out_.Add(new Issue("warn", id, code, a));
        var vx = q["visitapi"] as JsonObject;   // 一律 as JsonObject：`"visitapi": true` 这种脏数据不能让整页 500
        // 剧情任务（isStoryQuest / notDisplayedQuest）的 successMessageText 原版就是空串（服务端只对剧情任务压「没物品」的信），
        // 名字为空时 4.1 服务端拿章节名顶上（5.0 没核）：这两条对剧情任务降级，文案空只提示、没名字不报
        var story = Bool(q, "isStoryQuest") || Bool(q, "notDisplayedQuest");
        Basics(lib, id, q, vx, story, Err, Warn);
        ChapterAndStory(lib, id, q, vx, Err, Warn);
        var afters = Afters(vx);
        var owners = lib.ChapterOf(id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var deadlockSaid = PrereqLadder(lib, id, q, afters, owners, Err, Warn);
        if (afters.Count > 0) StartAfter(lib, id, afters, owners, deadlockSaid, Err);
        // 章节子任务的接 / 交不查：SPT 按章节清单先后自动开下一条（有原生前置的前置满足就开），目标做完服务端开的 instantComplete 自己交
        var noteIds = Notes(lib.Loc, q, Err, Warn);
        AreasAndTransit(lib, q, Err, Warn);
        NoteLinks(vx, noteIds, Err, Warn);
        TraderLists(lib, vx, Err, Warn);
        OrderAndItems(vx, Err);
        TextAndTrader(lib, id, q, story, Err, Warn);
        MissingPrereqs(lib, q, Err, Warn);
    }

    /// 基本项：id、跨包重复、成功信、字段类型 / 奖励 / 条件（见 Compatibility）、区域、目标、anyOf。
    static void Basics(Lib lib, string id, JsonObject q, JsonObject? vx, bool story, Action<string, string[]> err, Action<string, string[]> warn)
    {
        if (!IsMongoId(id)) err("bad_id", [id]);
        // 同一模组的另一个内容包里也有这条 id：加载时先来的赢、后来的整条跳过，两边只能留一份
        if (lib.Siblings != null && lib.Siblings.TryGetValue(id, out var otherPack)) warn("dup_id_pack", [otherPack]);
        if (!lib.VisitApiDb && !story && !HasText(lib.Loc, Str(q, "successMessageText"))) err("no_success_msg", []);
        Compatibility(id, q, lib.Loc, lib.VisitApiDb, err, warn);
        CheckZones(q, lib.Zones, lib.StockZones, lib.DlgComplete?.Contains(id) == true, err, warn);
        if (Conds(q, "AvailableForFinish").Count == 0) err("no_objectives", []);
        // anyOf：true = 全部目标任一达成即可交；数组 = 「二选一组」的目标 id（组内任一达成算组达成、组外照样全要）。
        // 组里的 id 必须是本任务的目标（一条都对不上会退回原生「全部达成」）；不到两条没意义；别的写法当没开
        if (vx?["anyOf"] is JsonArray anyGrp)
        {
            var finIds = Conds(q, "AvailableForFinish").Select(c => Str(c, "id")).ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var g in anyGrp) { var gid = g is JsonValue gv && gv.TryGetValue<string>(out var gs) ? gs : g?.ToJsonString() ?? ""; if (!finIds.Contains(gid)) err("anyof_bad_id", [Cut(gid)]); }
            if (anyGrp.Count < 2) warn("anyof_one", []);
        }
        else if (vx?["anyOf"] is JsonNode an && !(an is JsonValue av && av.TryGetValue<bool>(out _))) err("anyof_bad_id", [an.ToJsonString()]);
        else if (Bool(vx, "anyOf") && Conds(q, "AvailableForFinish").Count < 2) warn("anyof_one", []);
    }

    /// 章节和剧情标记：章节本身的规则、隐藏任务开了原生通知、章外的剧情标记、新建时落下的占位字。
    static void ChapterAndStory(Lib lib, string id, JsonObject q, JsonObject? vx, Action<string, string[]> err, Action<string, string[]> warn)
    {
        // 章节本身的规则（子任务就是它目标里的「完成任务」，见 Chapter）
        if (Bool(vx, "chapter")) Chapter(id, q, vx!, lib.All, lib.DlgAccept, err, warn);
        // 隐藏任务（notDisplayedQuest）还开着原生通知（canShowNotificationsInGame）：玩家可能看到本应隐藏的提示
        if (Bool(q, "notDisplayedQuest") && Bool(q, "canShowNotificationsInGame")) warn("hidden_notify", []);
        // 剧情标记（isStoryQuest）打在章外的单独任务上：插件当剧情任务处理（不进商人列表、原生横幅被拦、又没有章节横幅），接 / 交 / 完成全程无声
        if (Bool(q, "isStoryQuest") && !Bool(vx, "chapter") && !lib.SubIds.Contains(id) && !Bool(q, "notDisplayedQuest")) warn("story_outside_chapter", []);
        // 新建任务落的占位文案（q_new_* / ch_new_name，中英各一份）：是「还没写」不是写好了，按空白处理并点名
        foreach (var field in new[] { "name", "description", "successMessageText" })
            if (field == "successMessageText" && lib.QuietMail.Contains(id) && !ItemReward(q)) continue;   // 这封信不寄，占位字没人看得到
            else if (Str(q, field) is { Length: > 0 } pk && lib.Loc.Langs.Keys.Any(l => Placeholders.Contains(lib.Loc.Get(l, pk) ?? ""))) warn("placeholder_text", [field]);
    }

    /// 成功奖励里有物品（mailRewardsOnly 的章节只有这样完成信才寄得出去）。
    static bool ItemReward(JsonObject q) => ((q["rewards"] as JsonObject)?["Success"] as JsonArray)?.OfType<JsonObject>().Any(r => Str(r, "type") == "Item") == true;

    /// 前置阶梯。死锁：子任务把「自己所在的章节」当成前置（章节要等所有子任务成功才算成功，子任务又要等章节成功才接得到，永远开不了）。
    /// 兄弟子任务当原生前置只是提醒：原生前置在战局内不重算（没满足的任务服务端不下发），前置要是在战局里完成，这条要撤离后才开。
    /// 扫 AvailableForStart（只要求对方「进行中 / 可交」的不算前置）；同一条脏数据只出一个码：死锁 > 写了 startAfter 却没清原生前置 > 兄弟子任务当前置。回「死锁报过了没有」给 StartAfter 接着用。
    static bool PrereqLadder(Lib lib, string id, JsonObject q, List<string> afters, HashSet<string> owners, Action<string, string[]> err, Action<string, string[]> warn)
    {
        var sibs = lib.SiblingsOf(id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        // 同一条任务挂进两个章节：只按其中一章算门控和剧情页归属，另一章里它永远打不上勾
        if (owners.Count > 1) warn("sub_two_chapters", []);
        // 定时联系：兄弟子任务当原生前置且带 availableAfter 是唯一能定时的写法（SPT 起定时器靠的就是原生前置），不报；没带定时的兄弟原生前置照样报
        var timed = Conds(q, "AvailableForStart")
            .Where(c => Str(c, "conditionType") == "Quest" && c["availableAfter"] is JsonValue av && av.TryGetValue<double>(out var sec) && sec > 0)
            .Select(c => Str(c, "target")).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var deadlockSaid = false;   // 原生前置和 startAfter 都指着所在章节时只报一次，别一条脏数据两行同码
        foreach (var t in QuestRefs(Conds(q, "AvailableForStart").Where(c =>
            c["status"] is not JsonArray st || !st.Any(s => s is JsonValue v && v.TryGetValue<int>(out var n) && n is 2 or 3)).ToList()).Distinct(StringComparer.OrdinalIgnoreCase))
            if (owners.Contains(t)) { if (!deadlockSaid) err("sub_prereq_is_chapter", []); deadlockSaid = true; }
            else if (afters.Count > 0) err("startafter_with_prereq", [Cut(t)]);
            else if (sibs.Contains(t) && !timed.Contains(t)) warn("sub_prereq_is_sub", [Cut(t)]);
        return deadlockSaid;
    }

    /// visitapi.startAfter 的每一项：得是查得到的任务、不是自己；是所在章节 = 死锁（阶梯那边报过就不再报）；顺着走能绕回自己 = 成环
    /// （IdentityAndCycles 对同一条任务报了 quest_cycle 时撤掉这条 startafter_cycle，同一个环只报一种码）。
    static void StartAfter(Lib lib, string id, List<string> afters, HashSet<string> owners, bool deadlockSaid, Action<string, string[]> err)
    {
        // startAfter 可以是一组（任一成功就开），成环要按图搜：顺着每一项往前走，能走回自己就是环；走过的不再走，脏数据也不会死循环
        bool Loops(string from)
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var todo = new Stack<string>([from]);
            while (todo.TryPop(out var cur))
            {
                if (cur.Equals(id, StringComparison.OrdinalIgnoreCase)) return true;
                if (seen.Add(cur)) foreach (var next in lib.AftersOf(cur)) todo.Push(next);
            }
            return false;
        }
        foreach (var a in afters.Distinct(StringComparer.OrdinalIgnoreCase))
            if (!IsMongoId(a) || a.Equals(id, StringComparison.OrdinalIgnoreCase) || (!lib.Ids.Contains(a) && lib.Vanilla != null && !lib.KnownOutside(a))) err("startafter_bad", [Cut(a)]);
            else if (owners.Contains(a)) { if (!deadlockSaid) err("sub_prereq_is_chapter", []); deadlockSaid = true; }
            else if (Loops(a)) err("startafter_cycle", [Cut(a)]);
    }

    /// 日记：任务级 notes 和目标级 questNoteId，id 要 24 位 hex、正文要有字；回全部日记 id，给 noteLinks 对。
    static HashSet<string> Notes(LocaleStore loc, JsonObject q, Action<string, string[]> err, Action<string, string[]> warn)
    {
        var noteIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var n in (q["notes"] as JsonObject) ?? new JsonObject())
        {
            if (n.Value == null) continue;
            var nid = n.Value is JsonValue nv && nv.TryGetValue<string>(out var ns) ? ns : "";
            if (!IsMongoId(nid)) err("bad_note_id", [n.Key]);
            else if (!HasText(loc, nid)) warn("note_no_text", [n.Key]);
            noteIds.Add(nid);
        }
        // 目标级日记（questNoteId，目标打勾那一刻解锁）：同一套 id / 正文规则，名字标成 cond:<条件id 前 8 位>
        foreach (var c in Conds(q, "AvailableForFinish"))
        {
            var cn = Str(c, "questNoteId"); if (cn.Length == 0) continue;
            if (!IsMongoId(cn)) err("bad_note_id", ["cond:" + Cut(Str(c, "id"))]);
            else if (!HasText(loc, cn)) warn("note_no_text", ["cond:" + Cut(Str(c, "id"))]);
            noteIds.Add(cn);
        }
        return noteIds;
    }

    /// 藏身处设备等级和地图转移：设备号、目的地要是这台 SPT 认识的；两张表扫不到（null）就不查（扫不到 ≠ 不存在）。
    static void AreasAndTransit(Lib lib, JsonObject q, Action<string, string[]> err, Action<string, string[]> warn)
    {
        // 藏身处设备等级（HideoutArea）：设备号要是这台 SPT 认识的，等级不超过它的最高级（图书馆只有 1 级）；目标和接取条件两个桶都查
        if (lib.Areas != null)
            foreach (var c in Conds(q, "AvailableForStart").Concat(Conds(q, "AvailableForFinish")).Where(x => Str(x, "conditionType") == "HideoutArea"))
            {
                var a = c["areaType"] is JsonValue tv && tv.TryGetValue<int>(out var t) ? lib.Areas.FirstOrDefault(x => x.Type == t) : null;
                if (a == null) err("bad_area", [Cut(Str(c, "id")), c["areaType"]?.ToJsonString() ?? ""]);
                else if (a.Max > 0 && c["value"] is JsonValue vv && vv.TryGetValue<double>(out var lv) && lv > a.Max) err("area_level_high", [a.Zh, a.En, ((int)lv).ToString(), a.Max.ToString()]);
            }
        // 地图转移（计数器里的 TransitionLocation）：目的地要是这台机器上有的地图短 id 或 any；地图模组加的图这里扫不到，所以只 warn
        if (lib.TransitMaps != null)
            foreach (var c in Conds(q, "AvailableForFinish").SelectMany(Inner).Where(x => Str(x, "conditionType") == "TransitionLocation"))
                foreach (var t in (c["target"] as JsonArray)?.Select(v => v is JsonValue jv && jv.TryGetValue<string>(out var s) ? s : "") ?? [Str(c, "target")])
                    if (!t.Equals("any", StringComparison.OrdinalIgnoreCase) && !lib.TransitMaps.Contains(t, StringComparer.OrdinalIgnoreCase))
                        warn("bad_transit_map", [Cut(Str(c, "id")), t]);
    }

    /// 日记挂的物品 visitapi.noteLinks{日记id:[{type:item|offer|craft, tpl}]}：键必须是本任务的某条日记，物品必须是 24 位 hex。
    static void NoteLinks(JsonObject? vx, HashSet<string> noteIds, Action<string, string[]> err, Action<string, string[]> warn)
    {
        foreach (var (nid, arr) in (vx?["noteLinks"] as JsonObject) ?? new JsonObject())
        {
            if (!noteIds.Contains(nid)) warn("notelink_orphan", [Cut(nid)]);
            if (arr is not JsonArray links) { err("bad_note_link", [Cut(nid), "?"]); continue; }
            foreach (var l in links.OfType<JsonObject>())
            {
                var t = Str(l, "type");
                if (!IsMongoId(Str(l, "tpl")) || (t.Length > 0 && t is not ("item" or "offer" or "craft"))) err("bad_note_link", [Cut(nid), Str(l, "tpl").Length > 0 ? Cut(Str(l, "tpl")) : t]);
            }
        }
    }

    /// 商人名单：完成后开放访问（unlockDialogue）、完成后锁住（lockTraders）；写错的 id 游戏里不生效，这里存盘前点名。
    static void TraderLists(Lib lib, JsonObject? vx, Action<string, string[]> err, Action<string, string[]> warn)
    {
        // 完成后开放访问 visitapi.unlockDialogue[商人id]（服务端翻成原生 TraderDialogueUnlock 奖励）
        foreach (var u in (vx?["unlockDialogue"] as JsonArray) ?? new JsonArray())
        {
            var tid = u is JsonValue uv && uv.TryGetValue<string>(out var us) ? us : "";
            if (!IsMongoId(tid)) err("bad_unlock_trader", [tid]);
            else if (lib.KnownTraders.Count > 0 && !lib.KnownTraders.Contains(tid)) warn("unlock_unknown_trader", [Cut(tid)]);
            // 有 .dlg 的商人：4.1 插件的「访问」按钮只看它文件头的 tab 门，unlockDialogue 对他只压住金色电话（5.0 是不是这样没核过）
            else if (lib.DlgTraders?.Contains(tid) == true) warn("unlock_dlg_trader", [Cut(tid)]);
        }
        // 完成后锁住商人 visitapi.lockTraders[商人id]（服务端 QuestTraderLock）：写错的 id 服务端跳过、开服日志一行 Warning，这里存盘前就点名
        if (vx?["lockTraders"] is JsonNode ltn && ltn is not JsonArray) err("field_type", ["visitapi.lockTraders", "string[]"]);
        foreach (var u in (vx?["lockTraders"] as JsonArray) ?? new JsonArray())
        {
            var tid = u is JsonValue uv && uv.TryGetValue<string>(out var us) ? us : "";
            if (!IsMongoId(tid)) err("bad_lock_trader", [tid]);
            else if (lib.KnownTraders.Count > 0 && !lib.KnownTraders.Contains(tid)) warn("lock_unknown_trader", [Cut(tid)]);
        }
    }

    /// 章节显示顺序 visitapi.order（有就得是数字：服务端按数字读，别的类型当没标）和相关物品 visitapi.items。
    static void OrderAndItems(JsonObject? vx, Action<string, string[]> err)
    {
        if (vx?["order"] is JsonNode on && !(on is JsonValue ov && ov.TryGetValue<double>(out _))) err("bad_order", []);
        foreach (var it in (vx?["items"] as JsonArray) ?? new JsonArray())
        {
            // 物品可以带 craft: / offer: 前缀（服务端一律按普通物品挂），校验只看冒号后面那段
            var raw = it is JsonValue iv && iv.TryGetValue<string>(out var s) ? s : "";
            var tpl = raw.StartsWith("craft:") || raw.StartsWith("offer:") ? raw[6..] : raw;
            if (!IsMongoId(tpl)) err("bad_item", [it?.ToString() ?? ""]);
        }
    }

    /// 文案和商人：描述 / 名字有没有字（剧情任务不报，见 CheckQuest 的 story）、任务类型、商人 id、有失败条件就要有失败信。
    static void TextAndTrader(Lib lib, string id, JsonObject q, bool story, Action<string, string[]> err, Action<string, string[]> warn)
    {
        if (!story && !HasText(lib.Loc, Str(q, "description"))) warn("no_desc", []);
        if (!story && !(lib.VisitApiDb && lib.SubIds.Contains(id)) && !HasText(lib.Loc, Str(q, "name"))) warn("no_name", []);

        var type = Str(q, "type");
        if (type.Length > 0 && !Types.Contains(type)) err("bad_type", [type]);

        var trader = Str(q, "traderId");
        if (!IsMongoId(trader)) err("bad_trader", [trader]);
        else if (lib.KnownTraders.Count > 0 && !lib.KnownTraders.Contains(trader)) warn("unknown_trader", [trader]);

        if (!lib.VisitApiDb && !story && Conds(q, "Fail").Count > 0 && !HasText(lib.Loc, Str(q, "failMessageText")))
            warn("fail_no_msg", []);
    }

    /// 前置指向的任务：本库里没有 → 原版或兄弟包里有就算数（接在原版任务后面是最常见的写法），都没有才 err；拿不到原版表（没 SPT 数据）只能 warn（扫不到 ≠ 不存在）。
    static void MissingPrereqs(Lib lib, JsonObject q, Action<string, string[]> err, Action<string, string[]> warn)
    {
        foreach (var grp in new[] { "AvailableForStart", "AvailableForFinish", "Fail" })
            foreach (var target in QuestRefs(Conds(q, grp)))
                if (!lib.Ids.Contains(target) && !lib.KnownOutside(target))
                { if (lib.Vanilla == null) warn("missing_prereq", [target, grp]); else err("missing_prereq", [target, grp]); }
    }

    /// 对话里「仅当某任务处于某状态」的选项 / 触发点：推演这扇门是不是永远过不了，只认两种确凿的情况：任务是自动接下的（不会停在「可接取」）；
    /// 任务一接下目标就已达成（目标全是「前置任务已完成」，直接跳「可提交」，不会停在「进行中」）。例：收尾选项只写「进行中」，章节永远收不了口。
    static void CheckGates(IReadOnlyList<DlgLinks.DlgGate>? dlgGates, Dictionary<string, JsonObject> byId, List<Issue> out_)
    {
        foreach (var g in dlgGates ?? [])
        {
            if (!byId.TryGetValue(g.QuestId, out var gq)) continue;
            var gvx = gq["visitapi"] as JsonObject; var sa = Afters(gvx);
            var auto = sa.Count > 0 || Bool(gvx, "autoStart");
            var pre = sa.Concat(QuestRefs(Conds(gq, "AvailableForStart"))).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var fin = Conds(gq, "AvailableForFinish");
            var inst = fin.Count > 0 && fin.All(c => Str(c, "conditionType") == "Quest" && pre.Contains(Str(c, "target"))
                && c["status"] is JsonArray st && st.Any(s => s is JsonValue v && v.TryGetValue<int>(out var n) && n == 4));
            if (g.Statuses.Length == 0 || !g.Statuses.All(s => s == 1 && auto || s == 2 && inst)) continue;
            // ⚠️ 两个码各写一句字面量：test-i18n 靠扫 `new Issue(…, "码"` 认活文案，拼出来的码它看不见
            if (g.Statuses.Contains(2) && inst) out_.Add(new Issue("err", g.QuestId, "gate_never_inst", [g.File, g.Node, g.Text]));
            else out_.Add(new Issue("err", g.QuestId, "gate_never_auto", [g.File, g.Node, g.Text]));
        }
    }

    /// 文件一级的问题：读不动的任务文件、不是对象的条目、读不动的文案文件，再加同一个 id 出现在两份文件里。
    static void CheckFiles(QuestStore quests, LocaleStore loc, List<(string Id, string File, JsonObject Quest)> all, List<Issue> out_)
    {
        // 读不动的文件：这条必须显出来，否则用户只会看到"我的任务不见了"
        foreach (var (file, why) in quests.Broken) out_.Add(new Issue("err", "", "broken_file", [file, why]));
        // 文件读得动但某条不是对象（`"abc": 5`）：All()/Flatten 都会把它过滤掉，不报的话它就静默消失，
        // 而 SPT 那边反序列化会整份拒收
        foreach (var (file, obj) in quests.Files)
            foreach (var kv in obj)
                if (kv.Value is not JsonObject) out_.Add(new Issue("err", "", "bad_entry", [file, kv.Key]));
        foreach (var (lang, why) in loc.Broken) out_.Add(new Issue("err", "", "broken_locale", [lang, why]));

        // 同一个 id 出现在两个文件里：后加载的会把先加载的挤掉，游戏里只剩一个，非常难查
        foreach (var g in all.GroupBy(x => x.Id, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1))
            out_.Add(new Issue("err", g.Key, "dup_id", [string.Join(", ", g.Select(x => x.File))]));
        // 一个任务文件里不止一章：VisitAPI-Server 按文件认章节，只认其中一章，别的当普通任务、进游戏开不了 —— 每一章都点名
        foreach (var g in all.Where(x => Bool(x.Quest["visitapi"] as JsonObject, "chapter")).GroupBy(x => x.File, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1))
            foreach (var c in g) out_.Add(new Issue("err", c.Id, "file_two_chapters", [g.Key, g.Count().ToString()]));
    }

    /// 新建任务 / 章节时落下的占位文案：网页 VisitAPI.Web\src\shared\quest\copy.js 的 q_new_name / q_new_desc / q_new_mail / ch_new_name
    /// （dialogue\copy.js 也有一份 ch_new_name），中英各一份；⚠️ 改那边要同步这里。
    static readonly HashSet<string> Placeholders = new(StringComparer.Ordinal)
        { "新任务", "（还没写描述）", "（还没写完成邮件）", "新章节", "New quest", "(no description yet)", "(no completion mail yet)", "New chapter" };

    /// 写了「拿到物品就开始」（visitapi.startOnItems 非空数组）：算一条入口，chapter_no_entry 不报（5.0 游戏不认这个字段，网页上标了「5.0 不认」）。
    static bool StartsOnItems(JsonObject? vx) => vx?["startOnItems"] is JsonArray { Count: > 0 };

    /// 章节本身的规则：有子任务、有终章（可多个：任一终章成功整章结束）、有图标 / 横幅、不套章节、开得了头。
    static void Chapter(string id, JsonObject q, JsonObject vx, List<(string Id, string File, JsonObject Quest)> all, IReadOnlySet<string>? dlgAccept,
                        Action<string, string[]> err, Action<string, string[]> warn)
    {
        var conds = Conds(q, "AvailableForFinish");
        var subs = QuestRefs(conds).ToList();
        if (subs.Count == 0) err("chapter_no_subs", []);
        // 终章只标了一条、后面还排着别的：那一条一完成整章就收尾，后面的在游戏里显示成失败。标了几条 = 多结局，不提醒
        var steps = conds.Where(c => Str(c, "conditionType") == "Quest").ToList();
        var ends = steps.Where(c => Bool(c, "isFinisher")).ToList();
        if (ends.Count == 0) warn("chapter_no_finisher", []);
        else if (ends.Count == 1 && steps.IndexOf(ends[0]) is var at && at < steps.Count - 1)
            warn("chapter_finisher_early", [$"{at + 1}", Named(Str(ends[0], "target"), all), $"{steps.Count - 1 - at}"]);
        // 整章怎么开始：章节自己自动接 / 接在别的任务后面 / 对话（.dlg 或原生对话）接章节或它任一条子任务 / 章节或任一条子任务写了 startOnItems /
        // 章节或子任务的原生前置指向章外任务（见 OpensByPrereq）；一样都没有 = 永远不开始。子任务自己的 autoStart / startAfter 不算（要章节先开了才起作用）
        if (dlgAccept != null && !Bool(vx, "autoStart") && Afters(vx).Count == 0 && !StartsOnItems(vx) && !dlgAccept.Contains(id) && !subs.Any(dlgAccept.Contains)
            && !subs.Any(s => all.Any(x => x.Id.Equals(s, StringComparison.OrdinalIgnoreCase) && StartsOnItems(x.Quest["visitapi"] as JsonObject)))
            && !OpensByPrereq(id, q, subs, all))
            warn("chapter_no_entry", []);
        if (Str(vx, "icon").Length == 0) warn("chapter_no_icon", []);
        if (Str(q, "image").Length == 0) warn("chapter_no_banner", []);
        foreach (var s in subs)
            if (all.Any(x => x.Id.Equals(s, StringComparison.OrdinalIgnoreCase) && Bool(x.Quest["visitapi"] as JsonObject, "chapter")))
                err("chapter_sub_is_chapter", [Cut(s)]);
    }

    /// 章节靠原生前置开头（SPT 前置满足就把章节和那条任务一起开）：章节自己或任一条子任务的接取条件里有「章外某任务处于某状态」。
    /// 只认指向章外的：指着本章兄弟的，兄弟得先开、章节得先开，开不了头。
    static bool OpensByPrereq(string id, JsonObject chapter, List<string> subs, List<(string Id, string File, JsonObject Quest)> all)
    {
        bool Outside(string t) => !t.Equals(id, StringComparison.OrdinalIgnoreCase) && !subs.Contains(t, StringComparer.OrdinalIgnoreCase);
        if (QuestRefs(Conds(chapter, "AvailableForStart")).Any(Outside)) return true;
        return all.Any(x => subs.Contains(x.Id, StringComparer.OrdinalIgnoreCase) && QuestRefs(Conds(x.Quest, "AvailableForStart")).Any(Outside));
    }

    /// 24 位十六进制（SPT 的 MongoId）；null 回 false（请求体缺 id 时，如 trader-ok 的 {}、挂接的 questId:null）。
    public static bool IsMongoId([System.Diagnostics.CodeAnalysis.NotNullWhen(true)] string? s) =>
        s != null && s.Length == 24 && s.All(c => (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F'));

    /// 放进文案参数的 id 一律截前 8 位（24 位 hex 会把一行撑爆，8 位已经够认人）。
    static string Cut(string s) => s[..Math.Min(8, s.Length)];

    /// 放进文案参数的任务：有名字写名字，没有写 id 前 8 位。
    static string Named(string id, List<(string Id, string File, JsonObject Quest)> all) =>
        all.FirstOrDefault(x => x.Id.Equals(id, StringComparison.OrdinalIgnoreCase)).Quest is { } q && Str(q, "QuestName") is { Length: > 0 } name ? name : Cut(id);

    /// 取布尔开关：缺失、不是 bool 一律当 false。
    static bool Bool(JsonObject? o, string k) => o?[k] is JsonValue v && v.TryGetValue<bool>(out var b) && b;

    /// visitapi.startAfter：一个任务 id 或一组（任一成功就开；5.0 游戏不认这个字段）；不是字符串的项、不是字符串也不是数组的值原样转成文本留着，交给 startafter_bad 点名。
    internal static List<string> Afters(JsonObject? vx) => vx?["startAfter"] switch
    {
        null => [],
        JsonArray a => a.Select(n => n is JsonValue v && v.TryGetValue<string>(out var s) ? s : n?.ToJsonString() ?? "null").Where(s => s.Length > 0).ToList(),
        JsonValue v when v.TryGetValue<string>(out var s) => s.Length > 0 ? [s] : [],
        var other => [other.ToJsonString()],
    };

    /// 这个文案键在任意一种语言里有字（空白不算）：任务里存的是文案键、正文在文案库，哪个语言有就算有（作者可能只先写中文）。
    static bool HasText(LocaleStore loc, string key) =>
        key.Length > 0 && loc.Langs.Keys.Any(l => !string.IsNullOrWhiteSpace(loc.Get(l, key)));

    /// conditions 不是对象、桶不是数组（手写坏的 json）一律当空，别让整个校验 500。
    static List<JsonObject> Conds(JsonObject q, string group) =>
        ((q["conditions"] as JsonObject)?[group] as JsonArray)?.OfType<JsonObject>().ToList() ?? [];

    /// 条件里指向别的任务的那些 target（CounterCreator 会再套一层，得钻进去）。
    static IEnumerable<string> QuestRefs(List<JsonObject> conds)
    {
        foreach (var c in conds)
            foreach (var x in Inner(c))
                if (Str(x, "conditionType") == "Quest" && Str(x, "target").Length > 0)
                    yield return Str(x, "target");
    }

    static IEnumerable<JsonObject> Inner(JsonObject c) =>
        Str(c, "conditionType") == "CounterCreator"
            ? ((c["counter"] as JsonObject)?["conditions"] as JsonArray)?.OfType<JsonObject>() ?? []
            : [c];
}
