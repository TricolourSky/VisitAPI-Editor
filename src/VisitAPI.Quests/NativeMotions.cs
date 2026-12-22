using System.Text.Json;
using static VisitAPI.Quests.ReadOnlyJson;   // Field / Str：取字段，全项目共用那一份（见 ReadOnlyJson）

namespace VisitAPI.Quests;

/// 一个原版动作 / 语音：名字、原版用了几次、秒数（动作 = 各次时长的中位数，语音 = 第一次见到的 end − start，同服务端开服时填的）、原版用它的台词（中 / 英各几句）。
public sealed record StockMotion(string Id, int N, double Sec, List<string> Zh, List<string> En);

/// 一个商人的原版动作 / 语音（GET /api/dlg/motions）。Stock = 原版对话表里有他的 NPC 台词（服务端认的「原版商人」）；Nick = 服务端 Warning 里对他的叫法
/// （base.json 的 nickname，没有写 id）；Who = anim / voice → 名字 → 原版用过它的商人（Warning 里「谁有」，按原版表里第一次出现的顺序）。
public sealed record StockMotions(bool Stock, string Nick, List<StockMotion> Anims, List<StockMotion> Voices, Dictionary<string, Dictionary<string, List<string>>> Who);

/// 原版对话表（SPT_Data\templates\dialogue.json）里的动作 / 语音，读法同服务端 NativeMotions：只看 NPC 台词，说话人 = 台词的 TraderId、空的用对话的 Trader。
/// 读一次、按文件指纹缓存（同 NativeDialogues.AddonTraders，原版对话 20 MB）。
public static class NativeMotions
{
    /// 一个名字在一个说话人那儿：各次时长、用了几次、原版这几句的字幕（中 / 英，去重）
    sealed class Use { public List<double> T = []; public int N; public List<string> Zh = [], En = []; }
    /// 说话人 → 名字 → 用法（动作 / 语音各一张）；名字 → 用过它的说话人；说话人 → nickname
    sealed record Index(Dictionary<string, Dictionary<string, Use>> Anims, Dictionary<string, Dictionary<string, Use>> Voices,
        Dictionary<string, List<string>> WhoAnim, Dictionary<string, List<string>> WhoVoice, Dictionary<string, string> Nick);
    static (string Key, Index Data)? _cache;

    /// 这个商人的原版动作（原版用得多的在前）、语音（短的在前）；不是原版说话人（自定义商人）的两个空表。
    public static StockMotions Of(string sptData, string trader)
    {
        // 不是 SPT_Data\traders 里的商人（自定义商人）：不读 20 MB 的原版对话表
        if (sptData.Length == 0 || !QuestValidator.IsMongoId(trader) || !File.Exists(Path.Combine(sptData, "traders", trader, "base.json")))
            return new(false, trader, [], [], new() { ["anim"] = [], ["voice"] = [] });
        var x = Load(sptData);
        string Nick(string id) => x.Nick.GetValueOrDefault(id) is { Length: > 0 } n ? n : id;
        List<StockMotion> Rows(Dictionary<string, Dictionary<string, Use>> d, bool anim) => d.GetValueOrDefault(trader, []).Select(kv =>
            new StockMotion(kv.Key, kv.Value.N, anim ? Median(kv.Value.T) : kv.Value.T[0], kv.Value.Zh, kv.Value.En)).ToList();
        Dictionary<string, List<string>> Who(Dictionary<string, List<string>> d) => d.ToDictionary(kv => kv.Key, kv => kv.Value.Select(Nick).ToList());
        return new(x.Anims.ContainsKey(trader), Nick(trader),
            [.. Rows(x.Anims, true).OrderByDescending(r => r.N).ThenBy(r => r.Id, StringComparer.Ordinal)],
            // 语音按卡上显示的秒数（0.1 秒）从短到长，一样长的按名字
            [.. Rows(x.Voices, false).OrderBy(r => Math.Floor(r.Sec * 10 + 0.5)).ThenBy(r => r.Id.ToLowerInvariant(), StringComparer.Ordinal).ThenBy(r => r.Id, StringComparer.Ordinal)],
            new() { ["anim"] = Who(x.WhoAnim), ["voice"] = Who(x.WhoVoice) });
    }

    /// 读原版对话表和各商人的 base.json（nickname），按这组文件的指纹缓存；没有 SPT 数据就是空的
    static Index Load(string sptData)
    {
        var dir = Path.Combine(sptData, "traders");
        var bases = sptData.Length > 0 && Directory.Exists(dir) ? Directory.GetDirectories(dir).Select(d => Path.Combine(d, "base.json")).ToList() : [];
        var stock = Path.Combine(sptData, "templates", "dialogue.json");
        var key = Revision(bases.Append(stock));
        if (_cache is { } c && c.Key == key) return c.Data;
        var x = new Index(new(StringComparer.OrdinalIgnoreCase), new(StringComparer.OrdinalIgnoreCase), new(StringComparer.Ordinal), new(StringComparer.Ordinal), new(StringComparer.OrdinalIgnoreCase));
        using (var doc = sptData.Length > 0 ? Read(stock) : null)
            if (doc != null && Field(doc.RootElement, "elements") is { ValueKind: JsonValueKind.Array } elements)
                foreach (var e in elements.EnumerateArray()) Element(x, e);
        foreach (var b in bases) using (var d = Read(b)) if (d != null) x.Nick[Path.GetFileName(Path.GetDirectoryName(b)!)] = Str(d.RootElement, "nickname");
        _cache = (key, x);
        return x;
    }

    /// 一段原版对话里的每句 NPC 台词：说话人、语音、动作、这句的字幕（中文没有用英文，英文没有用中文）
    static void Element(Index x, JsonElement e)
    {
        if (Field(e, "Lines") is not { ValueKind: JsonValueKind.Array } lines) return;
        var loc = Field(e, "localization");
        string Say(string a, string b, string id) => (Str(Field(loc, a), id) is { Length: > 0 } s ? s : Str(Field(loc, b), id)).Trim();
        foreach (var l in lines.EnumerateArray())
        {
            if (!Str(l, "DialogSide").Equals("Npc", StringComparison.OrdinalIgnoreCase)) continue;
            var who = Str(l, "TraderId") is { Length: > 0 } own ? own : Str(e, "Trader");
            var data = Field(l, "AnimationData");
            var sid = Field(data, "subtitles") is { ValueKind: JsonValueKind.Array } subs && subs.GetArrayLength() > 0 ? Str(subs[0], "id") : "";
            var (zh, en) = sid.Length > 0 ? (Say("ch", "en", sid), Say("en", "ch", sid)) : ("", "");
            Learn(x.Voices, x.WhoVoice, who, Field(data, "lipSyncs"), "lipSyncId", zh, en, 2, true);
            Learn(x.Anims, x.WhoAnim, who, Field(data, "animations"), "animationId", zh, en, 3, false);
        }
    }

    /// 一句台词上的语音 / 动作记进索引：时长（语音只记第一次见到的）、用了几次、谁用过、例句（去重，最多 max 句）
    static void Learn(Dictionary<string, Dictionary<string, Use>> into, Dictionary<string, List<string>> who, string speaker, JsonElement list,
                      string idKey, string zh, string en, int max, bool firstOnly)
    {
        if (!into.TryGetValue(speaker, out var mine)) into[speaker] = mine = new(StringComparer.Ordinal);
        if (list.ValueKind != JsonValueKind.Array) return;
        foreach (var m in list.EnumerateArray())
        {
            if (Str(m, idKey) is not { Length: > 0 } id) continue;
            if (!mine.TryGetValue(id, out var u)) mine[id] = u = new Use();
            if (!firstOnly || u.T.Count == 0) u.T.Add(Num(m, "end") - Num(m, "start"));
            u.N++;
            if (zh.Length > 0 && u.Zh.Count < max && !u.Zh.Contains(zh)) u.Zh.Add(zh);
            if (en.Length > 0 && u.En.Count < max && !u.En.Contains(en)) u.En.Add(en);
            if (!who.TryGetValue(id, out var users)) who[id] = users = [];
            if (!users.Contains(speaker, StringComparer.OrdinalIgnoreCase)) users.Add(speaker);
        }
    }

    static double Num(JsonElement o, string key) => Field(o, key) is { ValueKind: JsonValueKind.Number } v ? v.GetDouble() : 0;

    /// 中位数（偶数个取中间两个的平均，同服务端）
    static double Median(List<double> t)
    {
        var s = t.Order().ToList();
        return s.Count % 2 == 1 ? s[s.Count / 2] : (s[s.Count / 2 - 1] + s[s.Count / 2]) / 2;
    }
}
