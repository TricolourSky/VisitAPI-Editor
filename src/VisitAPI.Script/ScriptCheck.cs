using VisitAPI.Compiler;

namespace VisitAPI.Script;

/// 存盘前的最后一道门：把刚写出来的 .dlg 和 .loc 用同一套读法读回来，和页面里的逐句比（都排成标准写法再比）。
/// 有一句不一样就点名那一句、整份不存。比如选项文字最后是「… if 你同意」——读回来 `if 你同意` 成了出现条件，文字被吃掉半截。
public static class ScriptCheck
{
    public static List<string> Diff(SDoc want, string dlg, Dictionary<string, string> locs, string stem)
    {
        var rows = locs.ToDictionary(kv => kv.Key, kv => LocFiles.Parse(kv.Value.Split('\n'), kv.Key, []), StringComparer.OrdinalIgnoreCase);
        var got = ScriptRead.Read(dlg, stem, rows);
        if (got.Old) return ["file"];
        var bad = new List<string>(got.Locked.Count > 0 ? ["locked"] : []);
        var c = new ScriptWrite.Ctx(want);
        if (want.Trader != got.Trader || (want.Trader != null && (want.Name ?? want.Trader) != got.Name)) bad.Add("trader");
        if (want.Start is { Length: > 0 } && want.Start != got.Start) bad.Add("start");
        if (want.Addon != got.Addon) bad.Add("addon");
        // 别名表两边都用 GetValueOrDefault：手造的请求 aliasOrder 里可能多一个别名表没有的名字，直接索引会抛 → 500
        if (!want.AliasOrder.SequenceEqual(got.AliasOrder) || want.AliasOrder.Any(a => want.Alias.GetValueOrDefault(a) != got.Alias.GetValueOrDefault(a))) bad.Add("quest");
        Head(want, got, c, bad);
        Triggers(want, got, c, bad);
        if (want.Nodes.Count != got.Nodes.Count) { bad.Add("nodes"); return bad; }
        for (var i = 0; i < want.Nodes.Count; i++) Node(want.Nodes[i], got.Nodes[i], c, bad);
        if (!Same(want.NameTr, got.NameTr)) bad.Add("trader");
        foreach (var lang in want.LocKeep.Keys.Union(got.LocKeep.Keys))
            if (!want.LocKeep.GetValueOrDefault(lang, []).SequenceEqual(got.LocKeep.GetValueOrDefault(lang, []))) bad.Add($".{lang}.loc");
        return bad.Distinct().ToList();
    }

    /// 文件头：first / scene / actor 照值比，tab / when 排成标准写法再比（when 的先后要一样：写在前面的先匹配）。
    static void Head(SDoc want, SDoc got, ScriptWrite.Ctx c, List<string> bad)
    {
        static string N(string? s) => s?.Trim() ?? "";
        string Tab(SDoc d) => d.Tab is { Length: > 0 } q && d.TabS.Count > 0 ? ScriptLines.Tab(q, d.TabS, c.Alias) : "";
        if (N(want.First) != N(got.First)) bad.Add("first");
        if (N(want.Scene) != N(got.Scene) || N(want.Actor) != N(got.Actor)) bad.Add("scene");
        if (Tab(want) != Tab(got)) bad.Add("tab");
        if (!want.When.Select(ScriptLines.When).SequenceEqual(got.When.Select(ScriptLines.When))) bad.Add("when");
    }

    static void Triggers(SDoc want, SDoc got, ScriptWrite.Ctx c, List<string> bad)
    {
        var order = LocWrite.TriggerOrder(want).ToList();
        if (order.Count != got.Triggers.Count) { bad.Add("triggers"); return; }
        for (var k = 0; k < order.Count; k++)
        {
            var i = order[k];
            // 译文只跟着提示语走：提示语空了，页面上留着的译文本来就用不上，不写、也不比
            var tr = want.Triggers[i].Prompt.Length > 0 && i < want.TrigTr.Count ? want.TrigTr[i] : null;
            if (ScriptLines.Trig(want.Triggers[i], c.Alias) != ScriptLines.Trig(got.Triggers[k], c.Alias) || !Same(tr, got.TrigTr[k]))
                bad.Add($"trigger {i + 1}");
        }
    }

    static void Node(SNode w, SNode g, ScriptWrite.Ctx c, List<string> bad)
    {
        var at = ScriptLines.NpcSlot(w);
        if (w.Name != g.Name || ScriptLines.Head(w.Name, w.Bg, w.Bgm) != ScriptLines.Head(g.Name, g.Bg, g.Bgm) || (w.Jump ?? "") != (g.Jump ?? ""))
            bad.Add($"<{w.Name}>");
        // 台词的语音、原版动作 / 语音跟着台词那一行走：没台词却挂着它们的，写不出去，读回来就没了 —— 也算不一样
        static string N(string? s) => s?.Trim() ?? "";
        if (w.Npc.Trim() != g.Npc || (w.Npc.Trim().Length > 0 && at != g.NpcAt) || !Same(w.NpcTr, g.NpcTr)
            || N(w.Audio) != N(g.Audio) || N(w.Anim) != N(g.Anim) || N(w.Voice) != N(g.Voice) || N(w.VoiceSec) != N(g.VoiceSec)) bad.Add($"<{w.Name}> npc");
        if (w.Narr.Count != g.Narr.Count || w.Opts.Count != g.Opts.Count) { bad.Add($"<{w.Name}>"); return; }
        for (var i = 0; i < w.Narr.Count; i++)
            if (ScriptLines.Narr(w.Narr[i], null) != ScriptLines.Narr(g.Narr[i], null) || !Same(w.Narr[i].Tr, g.Narr[i].Tr)) bad.Add($"<{w.Name}> > {i + 1}");
        for (var i = 0; i < w.Opts.Count; i++)
            if (ScriptLines.Opt(w.Opts[i], c.Alias) != ScriptLines.Opt(g.Opts[i], c.Alias) || !Same(w.Opts[i].Tr, g.Opts[i].Tr)) bad.Add($"<{w.Name}> #{i + 1}");
    }

    /// 两份译文表一样（空的不算一条）。
    static bool Same(Dictionary<string, string>? a, Dictionary<string, string>? b)
    {
        static Dictionary<string, string> Clean(Dictionary<string, string>? d) =>
            (d ?? []).Where(kv => kv.Value.Trim().Length > 0).ToDictionary(kv => kv.Key, kv => kv.Value.Trim(), StringComparer.OrdinalIgnoreCase);
        var x = Clean(a);
        var y = Clean(b);
        return x.Count == y.Count && x.All(kv => y.TryGetValue(kv.Key, out var v) && v == kv.Value);
    }
}
