using System.Text.RegularExpressions;
using VisitAPI.Compiler;

namespace VisitAPI.Script;

/// 存盘前的整套：拦写不出来的 → 补任务别名 → 写 .dlg 和各 .loc → 读回来核对。读回来和页面里的不一样
/// （文字里有会被当成指令的词、引号没配对、开头是 `-` `>` `#` `<节点>`…）就不存、点名是哪一句：写得出去、读回来就变样的文件，存一次剧情就坏了。
public static class ScriptSave
{
    public sealed class Built
    {
        public string Dlg = "";
        public Dictionary<string, string> Locs = new(StringComparer.OrdinalIgnoreCase);
        /// 不能存的地方（页面上的位置，如 `<A> #2`），空 = 可以存。
        public List<string> Bad = [];
    }

    /// 走一遍存盘前的整套。existing = 剧本旁边已有 .loc 的语言；questName = 任务 id → 任务名（给新挂的任务起别名用；查不到就写 24 位 id）。
    public static Built Build(SDoc sd, string stem, IEnumerable<string> existing, Func<string, string?> questName)
    {
        var b = new Built();
        b.Bad.AddRange(Unsupported(sd));
        if (b.Bad.Count > 0) return b;
        AddAliases(sd, questName);
        ParkKeep(sd);
        b.Dlg = ScriptWrite.Dlg(sd);
        b.Locs = LocWrite.Locs(sd, existing);
        b.Bad.AddRange(ScriptCheck.Diff(sd, b.Dlg, b.Locs, stem));
        return b;
    }

    // ───────────────────────── 5.0 写不出来的 ─────────────────────────

    /// 新语法写不出来的（好感加给别家商人、一条选项接 / 交几个任务、不认识的门；网页上本来给不出，这里是最后一道门），和换行这种写出去就把一行拆成两行的。
    /// 有几种带一句原因：位置后面跟 `{代码}`，网页按界面语言翻成一句话 —— voice_noline 没写台词配了语音 / 原版动作 / 原版语音、voice_sec 语音秒数不对、
    /// tab_none tab 一个状态都没勾、level_int 等级写了小数、level_big 等级的数太大、lang_bad 语言码不能当文件名、num_big 触发点的数太大。
    static List<string> Unsupported(SDoc sd)
    {
        var bad = new List<string>();
        if (sd.Locked.Count > 0) bad.Add("locked");
        foreach (var n in sd.Nodes) NodeBad(n, sd.Trader, bad);
        for (var i = 0; i < sd.Triggers.Count; i++)
        {
            var t = sd.Triggers[i];
            if (Nl(t.Prompt) || TrNl(i < sd.TrigTr.Count ? sd.TrigTr[i] : null)) bad.Add($"trigger {i + 1}");
            // 编译器不收的大数（DlgParser.MaxNumber）：先拦下来说原因（写出去读回来才锁的话，只说「locked、trigger N」看不出原因）
            else if (Big(t.Dist) || Big(t.Enter)) bad.Add($"trigger {i + 1} {{num_big}}");
        }
        if (Nl(sd.Name) || TrNl(sd.NameTr)) bad.Add("trader");
        if (Nl(sd.First) || Nl(sd.Scene) || Nl(sd.Actor) || Nl(sd.Tab)) bad.Add("head");
        if (!string.IsNullOrWhiteSpace(sd.Tab) && sd.TabS.Count == 0) bad.Add("tab {tab_none}");
        for (var i = 0; i < sd.When.Count; i++)
        {
            var levels = sd.When[i].Conds.Where(c => c.F == "level").ToList();
            if (levels.Any(c => c.V != Math.Floor(c.V))) bad.Add($"when {i + 1} {{level_int}}");
            else if (levels.Any(c => Math.Abs(c.V) > int.MaxValue)) bad.Add($"when {i + 1} {{level_big}}");   // 编译器同一道拦
        }
        foreach (var lang in Langs(sd).Where(l => !LangOk(l))) bad.Add($"lang {lang} {{lang_bad}}");
        return bad;
    }

    static void NodeBad(SNode n, string? trader, List<string> bad)
    {
        if (n.Jump is { Length: > 0 } && !ScriptWrite.HasJumpHolder(n)) bad.Add($"<{n.Name}> ->");
        if (Nl(n.Npc) || Nl(n.Name)) bad.Add($"<{n.Name}>");
        // 语音 / 原版动作 / 原版语音都挂在台词那一行上：没台词就写不出去
        if (n.Npc.Trim().Length == 0 && new[] { n.Audio, n.Anim, n.Voice }.Any(s => !string.IsNullOrWhiteSpace(s))) bad.Add($"<{n.Name}> npc {{voice_noline}}");
        // `voice 名字 秒数` 的秒数：编译器同一道规矩（DlgParser.VoiceSecondsOk）；没写名字的秒数写不出去
        else if (!string.IsNullOrWhiteSpace(n.VoiceSec) && (string.IsNullOrWhiteSpace(n.Voice) || !DlgParser.VoiceSecondsOk(n.VoiceSec.Trim())))
            bad.Add($"<{n.Name}> npc {{voice_sec}}");
        for (var i = 0; i < n.Narr.Count; i++) if (Nl(n.Narr[i].Text) || TrNl(n.Narr[i].Tr)) bad.Add($"<{n.Name}> > {i + 1}");
        if (TrNl(n.NpcTr)) bad.Add($"<{n.Name}> npc");
        for (var i = 0; i < n.Opts.Count; i++) if (OptBad(n.Opts[i], trader)) bad.Add($"<{n.Name}> #{i + 1}");
    }

    /// 语言码就是 .loc 文件名的一截：不许带路径字符、点、空白、控制字符，长度不超过 32（不拦的话 `en/../..` 能写到工作区外面）。
    /// ⚠️ 只拦会拼坏路径的，别收紧成只收 `en` / `es-mx` 那种写法：盘上已有的 `x.pt_BR.loc` 会连什么都不改都存不进。
    static bool LangOk(string lang) =>
        lang.Length is > 0 and <= 32 && lang.IndexOfAny(PathChars) < 0 && !lang.Any(c => char.IsWhiteSpace(c) || char.IsControl(c));

    static readonly char[] PathChars = ['/', '\\', ':', '*', '?', '"', '<', '>', '|', '.'];

    static IEnumerable<string> Langs(SDoc sd) =>
        LocWrite.Rows(sd).SelectMany(r => r.Tr.Keys).Concat(sd.LocKeep.Keys).Concat(sd.LocHead.Keys).Distinct(StringComparer.OrdinalIgnoreCase);

    /// .loc 末尾留着的旧译文，键正好被现在的某一句占了（`A.4` 原来对不上，现在 <A> 加了第 4 句）：键前面加 `~` 照样留着。
    /// 不加的话读回来它挂到新句子上（新句子凭空多一条旧译文），整份拒存、作者看不出原因。
    /// 加完撞上末尾已有的 `~A.4`（编辑器外改过两轮）就再加一个 `~`，不写两条同样的键（读回来只认第一条、整份拒存）。
    static void ParkKeep(SDoc sd)
    {
        var keys = LocWrite.Rows(sd).Select(r => r.Key).ToHashSet(StringComparer.Ordinal);
        foreach (var rows in sd.LocKeep.Values)
        {
            var taken = rows.Select(KeyOf).OfType<string>().ToHashSet(StringComparer.Ordinal);
            for (var i = 0; i < rows.Count; i++)
            {
                if (KeyOf(rows[i]) is not { } key || !keys.Contains(key)) continue;
                var park = "~" + key;
                while (taken.Contains(park) || keys.Contains(park)) park = "~" + park;
                taken.Add(park);
                rows[i] = new string('~', park.Length - key.Length) + rows[i];
            }
        }
    }

    static string? KeyOf(string row) { var eq = row.IndexOf('='); return eq > 0 ? row[..eq].Trim() : null; }

    static bool OptBad(SOpt o, string? trader)
    {
        var acts = ScriptLines.Acts(o).ToList();   // 下面只问有没有、有没有重样的，顺序无关
        return new[] { o.Gate, o.Gate2 }.Any(g => g != null && (g.Kind is not ("if" or "ifnot") || g.Q.Trim().Contains(' ')))
            || (o.Setst is { } ss && ss.Q.Trim().Contains(' '))
            || (!string.IsNullOrWhiteSpace(o.Done) && !Hex24.IsMatch(o.Done.Trim()))   // 目标只认 24 位 id（同编译器）
            || (o.Standing?.Who is { Length: > 0 } who && who != trader)
            || acts.Any(a => a.Q.Trim().Contains(' ') || a.Kind is not ("accept" or "complete" or "handover"))
            || acts.GroupBy(a => a.Kind).Any(g => g.Count() > 1)
            || Nl(o.T) || TrNl(o.Tr);
    }

    static bool Big(string? s) =>
        double.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v) && v > DlgParser.MaxNumber;

    static bool Nl(string? s) => s != null && (s.Contains('\n') || s.Contains('\r'));
    static bool TrNl(Dictionary<string, string>? tr) => tr != null && tr.Values.Any(Nl);

    // ───────────────────────── 任务别名 ─────────────────────────

    /// 新挂的任务（24 位 id）在文件头还没有别名：照转换器的规矩用任务名起一个（`quest 任务名 id`），正文写任务名。
    /// 查不到名字的就写 id（新语法也认）。没人用的别名不删 —— 那是作者自己写的行。
    public static void AddAliases(SDoc sd, Func<string, string?> questName)
    {
        // 文件里本来就直接写着 24 位 id 的（作者自己这么写的、转换器留下的）不动：只给这次新挂上的任务起别名，没改的行一个字不变
        var known = new HashSet<string>(sd.Alias.Values.Concat(RawIds(sd)), StringComparer.OrdinalIgnoreCase);
        var fresh = new List<int>();
        foreach (var q in QuestIds(sd).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (known.Contains(q) || !Hex24.IsMatch(q) || questName(q) is not { } name) continue;
            var alias = Unique(Clean(name), sd.Alias.Keys);
            if (alias.Length == 0) continue;
            sd.Alias[alias] = q;
            sd.AliasOrder.Add(alias);
            known.Add(q);
            fresh.Add(sd.AliasOrder.Count - 1);
        }
        if (fresh.Count > 0) QuestRows(sd, fresh);
    }

    /// 文件头补一行 `addon`（剧本商人是能加话的原版商人、作者没写）：记录放在 trader 那一行后面，写手照它写，存盘的回包带着它，页面跟上。
    public static void AddAddon(SDoc sd)
    {
        sd.Addon = true;
        if (sd.HeadRaw.Any(h => h.K == "addon")) return;
        sd.HeadRaw.Insert(sd.HeadRaw.FindIndex(h => h.K == "trader") + 1, new SHead { K = "addon" });
    }

    /// 一个 24 位十六进制（任务 id、商人 id）。保存即编译挑剧本（文件名 = 商人 id）、任务页认剧本（DlgLinks.Files）、挂接验文件名都用这一个，
    /// 和编译同一个口径（所以是 public）。
    public static readonly Regex Hex24 = new("^[0-9a-fA-F]{24}$", RegexOptions.Compiled);
    static readonly Regex AnyHex24 = new(@"(?<![0-9a-fA-F])[0-9a-fA-F]{24}(?![0-9a-fA-F])", RegexOptions.Compiled);

    /// 各行原文里直接写着的 24 位 id。
    static IEnumerable<string> RawIds(SDoc sd)
    {
        var raws = sd.HeadRaw.Select(h => h.Raw).Concat(sd.Triggers.Select(t => t.Raw))
            .Concat(sd.Nodes.SelectMany(n => n.Narr.Select(x => x.Raw).Concat(n.Opts.Select(o => o.Raw)).Append(n.NpcRaw)));
        return raws.OfType<string>().SelectMany(r => AnyHex24.Matches(r).Select(m => m.Value));
    }

    /// 这份剧本里提到的所有任务：选项的接 / 交 / 两道门 / 改状态 / ifitems，触发点的接 / 完成 / 开始 / 失败 / 门，文件头的 tab。
    public static IEnumerable<string> QuestIds(SDoc sd)
    {
        foreach (var o in sd.Nodes.SelectMany(n => n.Opts))
        {
            foreach (var a in ScriptLines.Acts(o)) yield return a.Q.Trim();
            foreach (var g in ScriptLines.Gates(o)) yield return g.Q.Trim();
            if (o.Setst is { Q.Length: > 0 } ss) yield return ss.Q.Trim();
            if (o.Ifitems is { Q.Length: > 0 } it) yield return it.Q;
        }
        foreach (var t in sd.Triggers)
            foreach (var q in new[] { t.Accept, t.Finish, t.Start, t.Fail, t.Gate.Split('=')[0] })
                if (q.Length > 0) yield return q;
        if (sd.Tab is { Length: > 0 } tab) yield return tab.Trim();
    }

    /// 别名要能当一个词用：同转换器（`QuestAliases.Sanitize`），空白换下划线，去掉会和语法打架的字符。
    static string Clean(string name) => Regex.Replace(Regex.Replace(name.Trim(), @"\s+", "_"), @"[<>|""#,=]", "");

    static string Unique(string alias, IEnumerable<string> taken)
    {
        var set = new HashSet<string>(taken, StringComparer.Ordinal);
        if (alias.Length == 0 || set.Add(alias)) return alias;
        for (var n = 2; ; n++) if (set.Add($"{alias}_{n}")) return $"{alias}_{n}";
    }

    /// 新别名的 quest 行：跟在最后一条 quest 行后面；一条都没有就在 start（没有就 trader）后面空一行再写。
    static void QuestRows(SDoc sd, List<int> fresh)
    {
        var rows = fresh.Select(i => new SHead { K = "quest", I = i }).ToList();
        var at = sd.HeadRaw.FindLastIndex(h => h.K == "quest");
        if (at < 0)
        {
            at = sd.HeadRaw.FindLastIndex(h => h.K == "start");
            if (at < 0) at = sd.HeadRaw.FindLastIndex(h => h.K == "trader");
            rows.Insert(0, new SHead { K = "raw", V = "" });
        }
        sd.HeadRaw.InsertRange(at + 1, rows);
    }
}
