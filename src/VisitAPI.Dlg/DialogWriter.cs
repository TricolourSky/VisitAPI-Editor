using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace VisitAPI.Dialog;

/// <summary>
/// 把 DialogTree 写回 .dlg 文本。
///
/// 原则：**能原样吐回的就原样吐回**。文件头按 HeadRaw 的顺序重放——注释和不认识的行照抄，
/// 可编辑的行从模型重新生成；节点体里的注释挂在各元素的 Lead 上，先吐注释再吐元素。
/// 这样"打开→立刻保存"应当与原文逐行一致（只有行尾多余空格会被 trim 掉）。
/// </summary>
public static class DialogWriter
{
    public static string Write(DialogTree t)
    {
        var sb = new StringBuilder();
        Head(t, sb);
        // 第一个节点前面不补空行：文件头自己的空行已经原样吐回来了（见 DialogParser），
        // 再补一个就会比原文多出一行。节点之间那一个照旧由这里统一生成。
        var first = true;
        foreach (var n in t.Nodes.Values) { Node(t, n, sb, first); first = false; }
        return sb.ToString();
    }

    static void Head(DialogTree t, StringBuilder sb)
    {
        var seen = new HashSet<string>();
        foreach (var h in t.HeadRaw)
        {
            var line = HeadLine(t, h);
            if (line == null) continue;
            sb.Append(line).Append('\n');
            seen.Add(h.Kind);
        }
        // 兜底：HeadRaw 缺了这两样也不能少（比如整棵树是代码里新建的，没经过解析）
        if (!seen.Contains("trader")) sb.Insert(0, Trader(t) + DialogLangs.Lines(t.NameTr) + "\n");
        if (!seen.Contains("start")) sb.Append("start: ").Append(t.Start).Append('\n');
    }

    static string HeadLine(DialogTree t, HeadLine h)
    {
        switch (h.Kind)
        {
            case "raw": return h.Raw;
            // 译文行（DialogLangs.Lines）紧跟在 trader: / trigger: 行后面，和解析时的归属规则对得上
            case "trader": return Trader(t) + DialogLangs.Lines(t.NameTr);
            case "start": return "start: " + t.Start;
            case "first": return t.First == null ? null : "first: " + t.First;
            case "actor": return t.Actor == null ? null : "actor: " + t.Actor;
            case "scene": return t.Scene == null ? null : "scene: " + t.Scene;
            case "tab": return t.TabQuestId == null ? null : "tab: " + Gate("if", Alias(t, t.TabQuestId), t.TabStatuses).Replace("if: ", "if ");
            case "quest":
                // 名字对不上就当这一行不存在：直接拿去索引是 KeyNotFound，
                // 保存 / 查看 .dlg 当场 500，而作者只是文件头里写了个没配对的别名。
                // 下标为负（前端送坏的 headRaw）同理，别让 ArgumentOutOfRange 顶掉本该给作者的提示
                if (h.Index < 0 || h.Index >= t.QuestAliasOrder.Count) return null;
                var k = t.QuestAliasOrder[h.Index];
                return t.QuestAliases.TryGetValue(k, out var qid) ? $"quest {k} = {qid}" : null;
            case "when":
                if (h.Index < 0 || h.Index >= t.WhenRules.Count) return null;
                var w = t.WhenRules[h.Index];
                var conds = string.Join(" ", w.Conds.Select(c => $"{c.Field}{(c.LessEq ? "<=" : ">=")}{Num(c.Value)}"));
                return $"when: {conds} -> {w.Node}";
            case "trigger":
                if (h.Index < 0 || h.Index >= t.Triggers.Count) return null;
                var g = t.Triggers[h.Index];
                return "trigger: " + (g.Raw ?? Trigger(t, g)) + DialogLangs.Lines(g.Tr);   // 有原文就照抄，别去动作者手填的坐标
            default: return null;
        }
    }

    static string Trader(DialogTree t) => $"trader: {t.TraderId}" + (t.DisplayName == null ? "" : $" \"{t.DisplayName}\"");

    static string Trigger(DialogTree t, DialogTrigger g)
    {
        var sb = new StringBuilder();
        sb.Append(g.Kind).Append(' ').Append(g.Place);
        if (g.Enter >= 0f) sb.Append(" enter ").Append(Num(g.Enter));   // 计时型没坐标
        else sb.Append($" ({Num(g.X)}, {Num(g.Y)}, {Num(g.Z)})");
        if (g.Node != null) sb.Append(" node ").Append(g.Node);
        if (g.Dist != 3f) sb.Append(" dist ").Append(Num(g.Dist));
        if (g.Radius != 1.2f) sb.Append(" radius ").Append(Num(g.Radius));   // 漏了这行 = 改过朝向容差的触发器一回写就退回默认
        if (g.Free) sb.Append(" free");
        if (g.Auto) sb.Append(" auto");
        if (g.Once) sb.Append(" once");
        if (g.AcceptId != null) sb.Append(" accept ").Append(Alias(t, g.AcceptId));
        if (g.FinishId != null) sb.Append(" finish ").Append(Alias(t, g.FinishId));
        if (g.FailId != null) sb.Append(" fail ").Append(Alias(t, g.FailId));
        if (g.IfQuestId != null) sb.Append(' ').Append(Gate("if", Alias(t, g.IfQuestId), g.IfStatuses).Replace("if: ", "if "));
        if (g.Prompt != null) sb.Append($" \"{g.Prompt}\"");
        return sb.ToString();
    }

    static void Node(DialogTree t, DialogNode n, StringBuilder sb, bool first = false)
    {
        if (!first) sb.Append('\n');
        foreach (var c in n.Lead) sb.Append(c).Append('\n');
        sb.Append('<').Append(n.Name).Append('>');
        var kv = Kv(("bg", n.Bg), ("anim", n.Anim), ("bgm", n.Bgm));
        if (kv != null) sb.Append(' ').Append(kv);
        sb.Append('\n');

        // 旁白 [0, NpcSlot) → 台词 → 旁白 [NpcSlot, 末尾)。作者把旁白写在台词后面，回写就还在后面
        var at = n.NpcSlot;
        for (var i = 0; i < at; i++) Narr(n.Narration[i], sb);
        // 台词清空了译文就不吐：空行 + 孤立译文行读回来是「译文行上面没东西可翻」→ Loss，文件从此拒存（10-29）；台词前的注释照留
        var npcLine = !string.IsNullOrEmpty(n.NpcText) || n.NpcAudio != null;
        if (npcLine || n.NpcLead.Count > 0)
        {
            foreach (var c in n.NpcLead) sb.Append(c).Append('\n');
            if (npcLine)
            {
                sb.Append(n.NpcText);
                if (n.NpcAudio != null) sb.Append(" | audio: ").Append(n.NpcAudio);
                sb.Append(DialogLangs.Lines(n.NpcTr)).Append('\n');   // 译文行紧跟台词（DialogLangs）
            }
        }
        for (var i = at; i < n.Narration.Count; i++) Narr(n.Narration[i], sb);
        foreach (var o in n.Options)
        {
            foreach (var c in o.Lead) sb.Append(c).Append('\n');
            sb.Append(OptionText(t, o)).Append(DialogLangs.Lines(o.Tr)).Append('\n');
        }
        if (n.JumpTo != null)
        {
            foreach (var c in n.JumpLead) sb.Append(c).Append('\n');
            sb.Append("-> ").Append(n.JumpTo).Append('\n');
        }
        foreach (var c in n.Tail) sb.Append(c).Append('\n');
    }

    public static string OptionText(DialogTree t, DialogOption o)
    {
        var line = "- " + o.Text + (o.Target == null ? "" : " -> " + o.Target);
        var directives = Directives(t, o);
        return line + (directives.Count == 0 ? "" : " | " + string.Join(", ", directives));
    }

    static void Narr(NarrationLine l, StringBuilder sb)
    {
        foreach (var c in l.Lead) sb.Append(c).Append('\n');
        sb.Append("> ").Append(l.Text);
        var k = Kv(("bg", l.Bg), ("anim", l.Anim), ("audio", l.Audio));
        if (k != null) sb.Append(" | ").Append(k);
        sb.Append(DialogLangs.Lines(l.Tr)).Append('\n');
    }

    /// <summary>指令的顺序照原格式：setstatus → 任务动作 → confirm → 门控 → 记号(set/ifvar) → 好感 → ifitems → once/always。</summary>
    static List<string> Directives(DialogTree t, DialogOption o)
    {
        var d = new List<string>();
        if (o.SetStatusId != null) d.Add($"setstatus: {Alias(t, o.SetStatusId)}" + (o.SetStatusValue == 3 ? "" : "=" + Status(o.SetStatusValue)));
        if (o.AcceptIds.Count > 0) d.Add("accept: " + string.Join(" ", o.AcceptIds.Select(x => Alias(t, x))));
        if (o.CompleteIds.Count > 0) d.Add("complete: " + string.Join(" ", o.CompleteIds.Select(x => Alias(t, x))));
        if (o.HandoverId != null) d.Add($"handover: {Alias(t, o.HandoverId)}");
        if (o.ConfirmKey != null) d.Add("confirm: " + o.ConfirmKey + (o.ConfirmNo == null ? "" : " -> " + o.ConfirmNo));
        if (o.IfQuestId != null) d.Add(Gate("if", Alias(t, o.IfQuestId), o.IfStatuses));
        if (o.IfNotQuestId != null) d.Add(Gate("ifnot", Alias(t, o.IfNotQuestId), o.IfNotStatuses));
        if (o.SetVarName != null) d.Add($"set: {o.SetVarName}={o.SetVarValue}");
        if (o.IfVarName != null) d.Add($"ifvar: {o.IfVarName}={o.IfVarValue}");
        if (o.StandingTraderId != null || o.StandingDelta != 0)
            d.Add("standing: " + (o.StandingTraderId != null ? o.StandingTraderId + "=" : "") + (o.StandingDelta > 0 ? "+" : "") + Num(o.StandingDelta));
        if (o.IfItems) d.Add(o.IfItemsId == null ? "ifitems" : $"ifitems: {Alias(t, o.IfItemsId)}");
        if (o.Once) d.Add("once");
        if (o.Always) d.Add("always");
        return d;
    }

    /// <summary>
    /// 解析时别名已经被换成真 ID 了（A() 干的）。回写时反查回去，
    /// 不然作者写的 `quest sora = 5043…` 还在文件头，下面却全变成裸 ID，读起来莫名其妙。
    /// </summary>
    static string Alias(DialogTree t, string id)
    {
        foreach (var kv in t.QuestAliases) if (kv.Value == id) return kv.Key;
        return id;
    }

    /// <summary>
    /// 状态号 → 名字。**越界必须扛住**：解析器遇到不认识的状态（作者把 <c>Success</c> 打成
    /// <c>Succes</c>）会记一条警告并返回 -1，那个 -1 会一路带到这里。直接拿去索引就是
    /// IndexOutOfRange —— 保存 / 查看 .dlg / 给选项挂任务当场 500，而作者只是拼错了一个词。
    /// 原样吐回数字：文件能存下去，警告还在，改不改由作者决定。
    /// </summary>
    static string Status(int i) =>
        i >= 0 && i < DialogParser.StatusNames.Length ? DialogParser.StatusNames[i] : i.ToString();

    /// <summary>解析器给的 -1（作者把 Success 拼成 Succes）不写回去：写成 `=-1` 会永久留在文件里且下次照样是 -1。
    /// 全是 -1 就整个 `=…` 都不写，回来是「门控缺少 =状态」的警告，和作者原来那行一样只是一处要改的地方。</summary>
    static string Statuses(List<int> s) => string.Join("/", s.Where(x => x >= 0).Select(Status));
    static string Gate(string key, string id, List<int> s) { var v = Statuses(s); return v.Length == 0 ? $"{key}: {id}" : $"{key}: {id}={v}"; }

    static string Kv(params (string k, string v)[] parts)
    {
        var s = parts.Where(p => !string.IsNullOrEmpty(p.v)).Select(p => $"{p.k}: {p.v}").ToList();
        return s.Count == 0 ? null : string.Join(" | ", s);
    }

    /// <summary>数字用不变文化格式化，去掉多余的 0——不然中文系统下小数点会变成逗号，文件直接废掉。</summary>
    static string Num(double v) => v.ToString("0.############", CultureInfo.InvariantCulture);
}
