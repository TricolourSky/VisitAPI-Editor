using VisitAPI.Compiler;
using VisitAPI.Script;

namespace VisitAPI.Quests;

/// 一条挂接：某个 .dlg 的某个节点的某个选项，按下去会对某个任务做某件事。
public sealed record DlgLink(string File, string Node, int Opt, string Text, string Action, string QuestId, int? Status = null);

/// .dlg 头部的触发点：玩家走到哪、按什么键打开这段对话。QuestId / Status = 出现条件里点名的任务；
/// Accept / Finish / Fail = 走到就发 / 判完成 / 判作废的任务（进图开始章节 -> start 章节 也算 Accept：走到这儿这个任务就开始了）。
public sealed record DlgTrigger(string File, string Kind, string Place, string Node,
                                string QuestId, string Status,
                                string? Accept = null, string? Finish = null, string? Fail = null);

/// 任务 ↔ 对话之间那根线：任务是 .dlg 里某个选项按下才发生的，这层关系只在 .dlg 文本里；这个类把它读出来，并由 C# 独占回写。
/// 读写走 ScriptFiles / ScriptSave（和对话页同一套），挂接只改那一条选项、别的行照原文（见 ScriptWrite）。
public static class DlgLinks
{
    /// 一条选项能对任务做的事。
    public static readonly string[] Actions = ["accept", "complete", "handover", "setstatus"];

    /// 扫工作区里所有 .dlg（文件名是 24 位十六进制的商人 id 才算剧本）。
    /// ⚠️ 认法要和保存即编译挑剧本（ScriptBuild.Scripts）同一个：不然编译不编的剧本，任务页照样能列、能挂接、算进接 / 交名单。
    public static IEnumerable<string> Files(string dlgDir) =>
        Directory.Exists(dlgDir)
            ? Directory.GetFiles(dlgDir, "*.dlg")
                .Where(x => x.EndsWith(".dlg", StringComparison.OrdinalIgnoreCase) && ScriptSave.Hex24.IsMatch(Path.GetFileNameWithoutExtension(x)))
                .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
            : [];

    /// 一处引用不到任何任务的 id：哪个文件、写的是什么。
    public sealed record DlgBadId(string File, string Id);

    /// 每份剧本读一遍，一次收齐：挂接、触发点、读不动的（Broken）、写错的任务 id、「仅当某任务处于某状态」的门
    /// （Gates，推演它是不是永远过不了，见 QuestValidator 的 gate_never_*）。读不动的文件只进 Broken，别的几样跳过它。
    public static (List<DlgLink> Links, List<DlgTrigger> Triggers, Dictionary<string, string> Broken, List<DlgBadId> BadIds, List<DlgGate> Gates)
        Scan(string dlgDir)
    {
        var links = new List<DlgLink>(); var trigs = new List<DlgTrigger>(); var gates = new List<DlgGate>();
        var broken = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var badIds = new List<DlgBadId>();
        foreach (var path in Files(dlgDir))
        {
            var name = Path.GetFileName(path);
            if (Load(path, broken) is not { } t) continue;
            // 别名没声明、写错的：游戏里查不到任何任务（编译器会报错，任务页也要点名）
            foreach (var q in ScriptSave.QuestIds(t).Distinct(StringComparer.OrdinalIgnoreCase).Where(q => !QuestValidator.IsMongoId(q)))
                badIds.Add(new DlgBadId(name, q));
            foreach (var n in t.Nodes)
                for (var i = 0; i < n.Opts.Count; i++)
                {
                    foreach (var a in ScriptLines.Acts(n.Opts[i]))
                        links.Add(new DlgLink(name, n.Name, i, n.Opts[i].T, a.Kind, a.Q.Trim()));
                    if (n.Opts[i].Setst is { Q.Length: > 0 } ss) links.Add(new DlgLink(name, n.Name, i, n.Opts[i].T, "setstatus", ss.Q.Trim(), ss.V));
                }
            // 有出现条件、或者会对任务做点什么的，都要列出来
            foreach (var g in t.Triggers)
                if (g.Gate.Length > 0 || g.Accept.Length > 0 || g.Start.Length > 0 || g.Finish.Length > 0 || g.Fail.Length > 0)
                    trigs.Add(new DlgTrigger(name, g.Kind, g.Place, g.Node, GateQuest(g.Gate), GateStatus(g.Gate),
                        Nz(g.Accept) ?? Nz(g.Start), Nz(g.Finish), Nz(g.Fail)));
            AddGates(name, t, gates);
        }
        return (links, trigs, broken, badIds, gates);
    }

    /// 读一份剧本；读不动或是 4.1 旧写法的记进 broken、回 null（任务页校验点名它：QuestApi.LibraryIssues 的 dlg_old_syntax / dlg_unreadable）。
    static SDoc? Load(string path, Dictionary<string, string> broken)
    {
        try
        {
            var t = ScriptFiles.Load(path);
            if (!t.Old) return t;
            broken[Path.GetFileName(path)] = "old_syntax";
        }
        catch (Exception e) { broken[Path.GetFileName(path)] = e.Message; }
        return null;
    }

    /// 一扇门：某个选项或触发点只在某任务处于某些状态时才出现。Text = 选项的字 / 触发点的提示语（报错时点名用）。
    public sealed record DlgGate(string File, string Node, string Text, string QuestId, int[] Statuses);

    /// 一份剧本里「仅当某任务处于某状态」的选项和触发点，先选项（按节点、按选项）后触发点；
    /// 只推演 if 门（只在这些状态出现），ifnot 是补集，永远推不出「过不了」。
    static void AddGates(string name, SDoc t, List<DlgGate> gates)
    {
        foreach (var n in t.Nodes)
            for (var i = 0; i < n.Opts.Count; i++)
                foreach (var g in ScriptLines.Gates(n.Opts[i]).Where(g => g.Kind == "if"))
                    gates.Add(new DlgGate(name, n.Name, n.Opts[i].T, g.Q.Trim(), [.. g.S]));
        foreach (var g in t.Triggers)
            if (g.Gate.Length > 0) gates.Add(new DlgGate(name, g.Node, g.Prompt, GateQuest(g.Gate), GateInts(g.Gate)));
    }

    static string? Nz(string s) => s.Length == 0 ? null : s;
    // 触发点的门 `任务=状态/状态`：拆法和状态表都用编译器那一份（没写状态 = 进行中，名字和 0～10 的数都认）
    static string GateQuest(string gate) => QuestStatuses.Split(gate).Quest;
    static string GateStatus(string gate) => QuestStatuses.Split(gate).Statuses ?? "Started";
    static int[] GateInts(string gate) => [.. QuestStatuses.OfGate(gate)];

    /// 挂上 / 摘掉一条挂接：改的是 .dlg 不是任务 json，只动那一条选项（别的行照原文，见 ScriptWrite）。questName = 任务 id → 任务名（文件头还没这个任务的别名时用它起一个）；
    /// packDir = 选中的任务库（内容包，或放着 quests\ 的 db 目录），挂上前拿它的任务试编这一行（null = 不试）；why = 挂不上（link_breaks）时编译器的原话。
    public static string? Apply(string dlgDir, string file, string node, int opt, string action, string questId, bool add,
                                Func<string, string?> questName, string? packDir, out string? why)
    {
        why = null;
        if (!Actions.Contains(action)) return "bad_action";
        if (!SafeName.Ok(file) || !file.EndsWith(".dlg", StringComparison.OrdinalIgnoreCase)) return "bad_name";
        if (!QuestValidator.IsMongoId(questId)) return "bad_quest_id";
        var path = Path.Combine(dlgDir, file);
        if (!File.Exists(path)) return "no_file";
        var source = ScriptFiles.Text(path);
        var t = ScriptFiles.Load(path);
        if (t.Old || t.Locked.Count > 0) return "unsafe_source";
        if (t.Nodes.FirstOrDefault(n => n.Name == node) is not { } n) return "no_node";
        if (opt < 0 || opt >= n.Opts.Count) return "no_option";
        if (Change(n.Opts[opt], action, questId, add) is { } refused) return refused;
        var langs = ScriptFiles.Locs(path).Select(x => x.Lang).ToList();
        var built = ScriptSave.Build(t, Path.GetFileNameWithoutExtension(path), langs, questName);
        if (built.Bad.Count > 0) return "bad_text";
        var trial = new Trial(path, node, opt, langs, questName, o => Change(o, action, questId, add));
        if (add && packDir != null && Breaks(trial, packDir) is { } said) { why = said; return "link_breaks"; }
        // 编辑器的请求是一个一个排队的，但记事本不排队：读完到写之前文件被改过就别写
        if (ScriptFiles.Text(path) != source) return "stale";
        TextFile.WriteScript(path, built);
        return null;
    }

    /// 挂上之后这一行编译会多报的错（一行两个原生任务动作、给一整章挂交付 / 改状态……；编译会拦、整批不进游戏）：拿任务库试编挂前、挂后两份，
    /// 多出来的错就不挂、回编译器原话（判法用编译器那一份，不另写）。有 quests\ 的任务库都试；试编抛异常（任务库形状怪）就当没试、照挂，保存即编译时再说。
    /// 包名同保存即编译（包文件夹名，见 ScriptBuild.Inputs）：加话剧本（addon）没包名编不了。
    static string? Breaks(Trial trial, string packDir)
    {
        var quests = Path.Combine(packDir, "quests");
        if (!Directory.Exists(quests)) return null;
        var inp = new BuildInputs
        {
            ScriptDir = Path.GetDirectoryName(Path.GetFullPath(trial.Path))!, QuestDir = quests,
            SkipQuestFile = ScriptBuild.IsStarter,   // 只跳过编出来的启动器，作者自己起名的 xxx_starter.json 照读
            PackName = Path.GetFileName(Path.TrimEndingDirectorySeparator(packDir)),
        };
        try
        {
            if (trial.Text(false) is not { } before || trial.Text(true) is not { } after) return null;
            var had = trial.LineErrors(before, inp);
            return trial.LineErrors(after, inp).FirstOrDefault(e => !had.Contains(e));
        }
        catch (Exception e) when (e is not OutOfMemoryException) { return null; }
    }

    /// 挂接前的试编：这份剧本、这一条选项、挂接改的那一下。
    sealed record Trial(string Path, string Node, int Opt, List<string> Langs, Func<string, string?> QuestName, Func<SOpt, string?> Change)
    {
        string Name => System.IO.Path.GetFileNameWithoutExtension(Path);

        /// 盘上这份照写手重排一遍，挂前（changed = false）、挂后各一份；写不出来回 null（不试）。
        /// ⚠️ 这一条选项两份都排成标准写法、不照抄原文：挂上后这一行是写手重排的（任务写别名），本来就有的错两份读起来才一样，不会被当成新错、拒挂。
        public string? Text(bool changed)
        {
            var t = ScriptFiles.Load(Path);
            if (t.Nodes.FirstOrDefault(n => n.Name == Node) is not { } n || Opt < 0 || Opt >= n.Opts.Count) return null;
            n.Opts[Opt].Raw = null;
            if (changed) Change(n.Opts[Opt]);
            var b = ScriptSave.Build(t, Name, Langs, QuestName);
            return b.Bad.Count > 0 ? null : b.Dlg;
        }

        /// 这条选项那一行的编译错误（去掉「第 N 行：」/「Line N: 」：挂上新任务可能多一行 quest 别名，行号会挪）
        public HashSet<string> LineErrors(string text, BuildInputs inp)
        {
            var lines = text.TrimStart((char)0xFEFF).Replace("\r\n", "\n").Split('\n');
            if (OptLine(lines) is not { } at) return [];
            QuietOthers(lines, at);
            return Build.Check(Name, lines, inp).Where(e => Lang.LineOf(e) == at).Select(Lang.NoLine).ToHashSet();
        }

        int? OptLine(string[] lines) => new DlgParser().Parse(Name, lines).Nodes.FirstOrDefault(n => n.Name == Node)?
            .Lines.Where(l => l.Kind == DlgKind.Choice).ElementAtOrDefault(Opt)?.SourceLine;

        /// 剧本别处有解析期的错（跳到不存在的节点、没声明的别名……）时编译器读完就停，这一行撞没撞车看不到：别处报错的那几行先当注释（行数不变）再读，
        /// 几轮之内清干净。这一行自己的、节点头的、不带行号的错不动（那种照样不往下编、照挂）。
        void QuietOthers(string[] lines, int at)
        {
            for (var round = 0; round < 5; round++)
            {
                var p = new DlgParser();
                p.Parse(Name, lines);
                var hit = p.Errors.Select(Lang.LineOf).Where(k => k > 0 && k != at && k <= lines.Length && !lines[k - 1].TrimStart().StartsWith('<')).Distinct().ToList();
                if (hit.Count == 0) return;
                foreach (var k in hit) lines[k - 1] = "# " + lines[k - 1];
            }
        }
    }

    /// 一条选项每种动作只能挂一个任务：同一种已挂了别的任务就不加（回 one_per_option，界面说人话）。
    /// 摘掉 handover 时，没写任务的 ifitems（看的就是这个 handover）一起摘掉，留着它编译报错。
    static string? Change(SOpt o, string action, string questId, bool add)
    {
        if (action == "setstatus") return ChangeStatus(o, questId, add);
        var acts = ScriptLines.Acts(o).ToList();
        var same = acts.FirstOrDefault(a => a.Kind == action);
        if (add)
        {
            if (same != null) return same.Q.Trim().Equals(questId, StringComparison.OrdinalIgnoreCase) ? null : "one_per_option";
            acts.Add(new SAct { Kind = action, Q = questId });
        }
        else if (same != null && same.Q.Trim().Equals(questId, StringComparison.OrdinalIgnoreCase))
        {
            acts.Remove(same);
            if (action == "handover" && o.Ifitems is { Q.Length: 0 }) o.Ifitems = null;
        }
        else return null;
        o.Act = acts.FirstOrDefault();
        o.ExtraActs = acts.Count > 1 ? acts.Skip(1).ToList() : null;
        return null;
    }

    /// 改状态：任务页挂上时选不了状态，推到「已完成」（只认进行中 / 已完成 / 已失败，状态到对话页的选项「更多」里改）。
    static string? ChangeStatus(SOpt o, string questId, bool add)
    {
        var same = o.Setst is { } cur && cur.Q.Trim().Equals(questId, StringComparison.OrdinalIgnoreCase);
        if (add)
        {
            if (o.Setst != null && !same) return "one_per_option";
            o.Setst ??= new SSetSt { Q = questId, V = QuestStatuses.Success };
        }
        else if (same) o.Setst = null;
        return null;
    }
}
