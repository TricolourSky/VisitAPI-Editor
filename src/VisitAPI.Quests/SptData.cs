using System.Text.Json;
using System.Text.Json.Nodes;

namespace VisitAPI.Quests;

public sealed record NamedId(string Id, string Zh, string En);
/// 藏身处设备：Type 就是任务条件 HideoutArea 的 areaType 号，Max 是它的最高等级（0 = 不知道，不查）。
public sealed record AreaRow(int Type, string Zh, string En, int Max);
/// 一张图的撤离点：Map 是短 Id（任务条件 Location.target 填的，如 bigmap / Interchange），Id 是 _Id（和 Maps() 对得上），
/// Exits 的 Name 就是 ExitName.exitName 填的值，中英名走全局文案（键就是撤离点名，没有就照抄）。
public sealed record ExitRow(string Name, string Zh, string En);
public sealed record MapExits(string Map, string Id, List<ExitRow> Exits);
public sealed record ItemRow(string Id, string Cat, string Zh, string En, int Price);
/// 一个物品分类；Icon 是分类图标的文件名（如 icon_ammo_boxes.png，在 SPT_Data\images\handbook\ 下）。
/// 货架预览画的就是它：SPT 没有单件物品的图标，只有分类这一级有。
public sealed record CatRow(string Id, string Parent, string Zh, string En, string Icon);

/// 只读 SPT_Data：商人、地图、物品的清单全从游戏自带的数据里读（作者不用背 24 位 id，编辑器里能选的游戏里就一定认）；加载一次缓存住。
public sealed class SptData
{
    readonly string _db;
    public SptData(string databaseDir) => _db = databaseDir;
    public bool Ok => _db.Length > 0 && Directory.Exists(_db);

    List<NamedId>? _traders, _maps;
    List<AreaRow>? _areas;
    List<MapExits>? _exits;
    List<ItemRow>? _items;
    List<CatRow>? _cats;
    List<string>? _botTypes;
    Dictionary<string, string>? _zh, _en;
    HashSet<string>? _questIds;
    string? _revision;
    long? _listedAt;

    /// 盘上变了就把内部的表清掉重读；3 秒内刚列过目录就不再列（货架页每张分类图标、头像都走这里，一张图列一遍 387 个文件太慢）。
    public void Refresh()
    {
        if (_listedAt is { } t && Environment.TickCount64 - t < 3000) return;
        _listedAt = Environment.TickCount64;
        var files = Ok ? Directory.GetFiles(_db, "*.json", new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint }) : [];
        var revision = _db + ReadOnlyJson.Revision(files);
        if (_revision == revision) return;
        _revision = revision;
        _traders = _maps = null; _areas = null; _exits = null; _items = null; _cats = null;
        _botTypes = null; _zh = _en = null; _questIds = null; _appear = null; _byTpl = null; _iconOf = null;
    }

    /// 原版任务的 id（templates\quests.json 的顶层键，只读键不物化整棵树）；校验「前置指向的任务不存在」拿它兜底（接在原版任务后面是最常见的写法）。
    public IReadOnlySet<string>? QuestIds() => _questIds ??= LoadQuestIds();
    HashSet<string>? LoadQuestIds()
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var p = Path.Combine(_db, "templates", "quests.json");
        if (!File.Exists(p)) return null;
        try
        {
            using var doc = JsonDocument.Parse(JsonBytes.Read(p));
            foreach (var e in doc.RootElement.EnumerateObject()) set.Add(e.Name);
        }
        catch { return null; }
        return set;
    }

    /// SPT 认识的 bot 类型 = bots\types 下的文件名（全小写）；WTT 拿配置的文件名直接查这张表、对不上只 log 一句就跳过，编辑器照它拦拼错的名字。
    public List<string> BotTypes() => _botTypes ??= LoadBotTypes();
    List<string> LoadBotTypes()
    {
        var dir = Path.Combine(_db, "bots", "types");
        if (!Directory.Exists(dir)) return [];
        return Directory.GetFiles(dir, "*.json")
            .Select(f => Path.GetFileNameWithoutExtension(f).ToLowerInvariant())
            .OrderBy(x => x, StringComparer.Ordinal).ToList();
    }

    Dictionary<string, JsonNode?>? _appear;

    /// 某个 bot 类型的原版 appearance（默认服装池）：「恢复默认」就是把这份原样写回去，SPT 的 bots\types\<类型>.json 本来就是正本，编辑器不另存。
    /// 用到哪个读哪个并缓存（全读一遍要十几 MB）；吐出去的是副本，免得调用方改坏缓存。
    public JsonNode? BotAppearance(string type)
    {
        _appear ??= new Dictionary<string, JsonNode?>(StringComparer.OrdinalIgnoreCase);
        if (!_appear.TryGetValue(type, out var node)) _appear[type] = node = ReadAppearance(type);
        return node?.DeepClone();
    }

    JsonNode? ReadAppearance(string type)
    {
        // 类型名是拿来拼文件名的，走 SafeName 牢笼（含 C:x 这种盘符相对路径）
        if (!SafeName.Ok(type)) return null;
        var p = Path.Combine(_db, "bots", "types", type + ".json");
        if (!File.Exists(p)) return null;
        // 先转字符串再 Parse：JsonBytes.Read 已经去过 BOM，和 BotLookStore 走同一条路子
        try { return JsonNode.Parse(System.Text.Encoding.UTF8.GetString(JsonBytes.Read(p)))?["appearance"]; }
        catch { return null; }
    }

    /// 这台 SPT 认识哪些语言（locales\global\*.json 的文件名，如 ch / en / ru）；模组 db\locales 里不在这张表上的文件 SPT 一律报错。
    public HashSet<string> GlobalLangs()
    {
        var dir = Path.Combine(_db, "locales", "global");
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (Directory.Exists(dir)) foreach (var f in Directory.GetFiles(dir, "*.json")) set.Add(Path.GetFileNameWithoutExtension(f));
        return set;
    }

    /// 全局文案（物品名、地图名都在里面，键形如 "<id> Name"）；坏文件当空表（一份写坏的 global\ch.json 不该让 /api/quests 整个 500，读法见 ReadOnlyJson.Locale）。
    Dictionary<string, string> Loc(string lang)
    {
        var cached = lang == "ch" ? _zh : _en;
        if (cached != null) return cached;
        var d = ReadOnlyJson.Locale(Path.Combine(_db, "locales", "global", lang + ".json"));
        if (lang == "ch") _zh = d; else _en = d;
        return d;
    }

    string Name(string id) => Loc("ch").GetValueOrDefault(id + " Name", "");
    string NameEn(string id) => Loc("en").GetValueOrDefault(id + " Name", "");

    public List<NamedId> Traders() => _traders ??= LoadTraders();
    List<NamedId> LoadTraders()
    {
        var dir = Path.Combine(_db, "traders");
        var list = new List<NamedId>();
        if (!Directory.Exists(dir)) return list;
        foreach (var d in Directory.GetDirectories(dir))
            if (ReadTrader(d) is { } t) list.Add(t);
        return list.OrderBy(x => x.En, StringComparer.OrdinalIgnoreCase).ToList();
    }

    /// 一个商人的 base.json → 名字表的一行。整个包在 try 里、取字段走 ReadOnlyJson.Str：文件坏了、不是对象、_id 不是字符串，都只跳过这一个商人；
    /// nickname 不是字符串当没写；没写 _id 拿文件夹名，写了却读不出字（数字、null）= 不知道它是谁，不加空 id 那一行。
    NamedId? ReadTrader(string d)
    {
        var p = Path.Combine(d, "base.json");
        if (!File.Exists(p)) return null;
        try
        {
            using var doc = JsonDocument.Parse(JsonBytes.Read(p));
            var r = doc.RootElement;
            if (r.ValueKind != JsonValueKind.Object) return null;
            var id = r.TryGetProperty("_id", out _) ? ReadOnlyJson.Str(r, "_id") : Path.GetFileName(d);
            if (id.Length == 0) return null;
            var nick = ReadOnlyJson.Str(r, "nickname");
            var zh = Loc("ch").GetValueOrDefault(id + " Nickname", nick);
            var en = Loc("en").GetValueOrDefault(id + " Nickname", nick);
            return new NamedId(id, zh.Length > 0 ? zh : nick, en.Length > 0 ? en : nick);
        }
        catch { return null; }   // 一个商人的 base.json 坏了，跳过它别拖垮全表
    }

    public List<NamedId> Maps() => _maps ??= LoadMaps();
    List<NamedId> LoadMaps()
    {
        var dir = Path.Combine(_db, "locations");
        var list = new List<NamedId> { new("any", "任意地点", "Any") };
        if (!Directory.Exists(dir)) return list;
        foreach (var d in Directory.GetDirectories(dir).OrderBy(x => x))
        {
            var id = PeekLocation(Path.Combine(d, "base.json"));
            if (id.Length == 0) continue;
            var zh = Name(id);
            if (zh.Length == 0) continue;                    // 没有本地化名字的多是开发用图，别摆给作者看
            // 白天/夜晚工厂、两张中心区共用同一个名字，把目录名括进去才分得开
            var (zhTag, enTag) = Suffix(Path.GetFileName(d));
            list.Add(new NamedId(id, zh + zhTag, NameEn(id) + enTag));
        }
        return list;
    }

    /// 后缀也分语言（英文名后面挂个「（白天）」会穿帮）。
    static (string Zh, string En) Suffix(string dirName) => dirName switch
    {
        "factory4_day" => ("（白天）", " (day)"),
        "factory4_night" => ("（夜间）", " (night)"),
        "sandbox_high" => ("（高级）", " (high)"),
        _ => ("", ""),
    };

    /// 藏身处设备表：名字以全局文案 hideout_area_<n>_name 为准（圣诞树这种季节设备 areas.json 里没有、文案里有），最高等级取 hideout\areas.json 的 stages 键；
    /// 任务条件 HideoutArea 的 areaType 填的就是这个号。
    public List<AreaRow> Areas() => _areas ??= LoadAreas();
    List<AreaRow> LoadAreas()
    {
        var max = new Dictionary<int, int>();
        var p = Path.Combine(_db, "hideout", "areas.json");
        if (File.Exists(p))
            try
            {
                using var doc = JsonDocument.Parse(JsonBytes.Read(p));
                foreach (var a in doc.RootElement.EnumerateArray())
                    if (a.TryGetProperty("type", out var t) && t.TryGetInt32(out var type) && a.TryGetProperty("stages", out var st) && st.ValueKind == JsonValueKind.Object)
                        max[type] = st.EnumerateObject().Select(s => int.TryParse(s.Name, out var n) ? n : 0).DefaultIfEmpty(0).Max();
            }
            catch { }   // 坏文件只丢等级上限，名字表照给
        var list = new List<AreaRow>();
        foreach (var (k, en) in Loc("en"))
            if (k.StartsWith("hideout_area_", StringComparison.Ordinal) && k.EndsWith("_name", StringComparison.Ordinal) && int.TryParse(k[13..^5], out var type))
                list.Add(new AreaRow(type, Loc("ch").GetValueOrDefault(k, en), en, max.GetValueOrDefault(type)));
        foreach (var type in max.Keys.Where(t => list.All(a => a.Type != t)))
            list.Add(new AreaRow(type, "设备 " + type, "Area " + type, max[type]));
        return list.OrderBy(x => x.Type).ToList();
    }

    /// 各图撤离点（「幸存撤离」目标限定地图 / 指定撤离点用）：只列 Maps() 摆出来的那些图，base.json 整份解析一次缓存住。
    public List<MapExits> Exits() => _exits ??= LoadExits();
    List<MapExits> LoadExits()
    {
        var list = new List<MapExits>();
        var dir = Path.Combine(_db, "locations");
        if (!Directory.Exists(dir)) return list;
        var shown = Maps().Select(m => m.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var d in Directory.GetDirectories(dir).OrderBy(x => x))
        {
            var p = Path.Combine(d, "base.json");
            if (!File.Exists(p) || new FileInfo(p).Length > MaxPeek) continue;
            try
            {
                using var doc = JsonDocument.Parse(JsonBytes.Read(p));
                var r = doc.RootElement;
                var id = r.TryGetProperty("_Id", out var mi) ? mi.GetString() ?? "" : "";
                if (!shown.Contains(id) || !r.TryGetProperty("Id", out var si) || !r.TryGetProperty("exits", out var ex) || ex.ValueKind != JsonValueKind.Array) continue;
                var rows = ex.EnumerateArray().Select(e => e.TryGetProperty("Name", out var n) ? n.GetString() ?? "" : "").Where(n => n.Length > 0).Distinct()
                    .Select(n => new ExitRow(n, Loc("ch").GetValueOrDefault(n, n), Loc("en").GetValueOrDefault(n, n))).ToList();
                list.Add(new MapExits(si.GetString() ?? "", id, rows));
            }
            catch { }   // 一张图的 base.json 坏了就少这一张，别拖垮整表
        }
        return list;
    }

    /// 整读的上限，防将来 SPT 把 base.json 撑大（目前最大约 322KB）。
    const int MaxPeek = 8 * 1024 * 1024;

    /// 从地图的 base.json 里挖 _Id。⚠️ 别只读文件开头：街区的 _Id 在 30 万字节之后，只读前 256KB 整张图会从地图列表里静默消失。
    static string PeekLocation(string path)
    {
        if (!File.Exists(path)) return "";
        using var fs = File.OpenRead(path);
        var take = (int)Math.Min(fs.Length, MaxPeek);
        var buf = new byte[take];
        var n = fs.ReadAtLeast(buf, take, throwOnEndOfStream: false);
        var text = System.Text.Encoding.UTF8.GetString(buf, 0, n);
        var id = System.Text.RegularExpressions.Regex.Match(text, "\"_Id\"\\s*:\\s*\"([^\"]+)\"");
        return id.Success ? id.Groups[1].Value : "";
    }

    Dictionary<string, ItemRow>? _byTpl;
    Dictionary<string, string>? _iconOf;

    /// tpl → handbook 里那一条（中英名 + 分类 + 参考价）。
    public ItemRow? ItemOf(string tpl)
    {
        if (_byTpl == null)
        {
            _byTpl = new Dictionary<string, ItemRow>(StringComparer.OrdinalIgnoreCase);
            // ⚠️ 手写循环不用 ToDictionary：handbook 里出现过重复 id，ToDictionary 会直接抛（500 会把本该给作者的人话顶掉）
            foreach (var i in Handbook().Items) _byTpl[i.Id] = i;
        }
        return _byTpl.GetValueOrDefault(tpl);
    }

    /// tpl → 它所属分类的图标文件名（如 icon_ammo_boxes.png）；SPT 没有单件物品的图标，货架预览只能画到分类粒度。
    public string IconOf(string tpl)
    {
        if (_iconOf == null)
        {
            var (cats, items) = Handbook();
            var byCat = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var c in cats) if (c.Icon.Length > 0) byCat[c.Id] = c.Icon;
            _iconOf = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var i in items)
                if (byCat.TryGetValue(i.Cat, out var ic)) _iconOf[i.Id] = ic;
        }
        return _iconOf.GetValueOrDefault(tpl, "");
    }

    /// 分类图标的真实路径。⚠️ 只收裸文件名、路径由服务端自己拼（带分隔符或 .. 的直接拒）。
    public string? IconPath(string name)
    {
        if (!SafeName.Ok(name) || !name.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) return null;
        var p = Path.Combine(_db, "..", "images", "handbook", name);
        return File.Exists(p) ? p : null;
    }

    /// SPT 自带商人头像的真实路径（images\trader\avatar\<商人id>.png）；id 是拿来拼文件名的，只认字母数字。自定义商人没有，回 null，界面退回剪影。
    public string? TraderAvatar(string id)
    {
        if (id.Length == 0 || id.Length > 32 || !id.All(char.IsAsciiLetterOrDigit)) return null;
        var dir = Path.Combine(_db, "..", "images", "trader", "avatar");
        foreach (var ext in new[] { ".png", ".jpg" })
        {
            var p = Path.Combine(dir, id + ext);
            if (File.Exists(p)) return p;
        }
        return null;
    }

    public (List<CatRow> Cats, List<ItemRow> Items) Handbook()
    {
        if (_cats != null && _items != null) return (_cats, _items);
        var cats = new List<CatRow>(); var items = new List<ItemRow>();
        var p = Path.Combine(_db, "templates", "handbook.json");
        JsonDocument? hb = null;
        if (File.Exists(p)) { try { hb = JsonDocument.Parse(JsonBytes.Read(p)); } catch { hb = null; } }   // 坏了就当没有 handbook：物品表空、页面不崩
        if (hb != null)
        {
            using var doc = hb;
            // 分类 / 物品不是数组、数组里混了不是对象的、价格不是数字：只跳过那一项、不加空行（别让脏 handbook 整页 500）
            foreach (var c in Objects(ReadOnlyJson.Field(doc.RootElement, "Categories")))
            {
                var id = ReadOnlyJson.Str(c, "Id");
                // 分类名的键就是分类 id 本身，不带 " Name" 后缀
                // Icon 存的是 /files/handbook/xxx.png，只留文件名：路径由服务端自己拼，免得它被当成随便读盘的入口
                cats.Add(new CatRow(id, ReadOnlyJson.Str(c, "ParentId"),
                    Loc("ch").GetValueOrDefault(id, ""), Loc("en").GetValueOrDefault(id, ""),
                    Path.GetFileName(ReadOnlyJson.Str(c, "Icon"))));
            }
            foreach (var it in Objects(ReadOnlyJson.Field(doc.RootElement, "Items")))
            {
                var id = ReadOnlyJson.Str(it, "Id");
                var price = ReadOnlyJson.Field(it, "Price") is { ValueKind: JsonValueKind.Number } pr && pr.TryGetInt32(out var v) ? v : 0;
                items.Add(new ItemRow(id, ReadOnlyJson.Str(it, "ParentId"), Name(id), NameEn(id), price));
            }
        }
        _cats = cats; _items = items;
        return (cats, items);
    }

    /// 数组里是对象的那些条目；本身不是数组 = 一条都没有。
    static IEnumerable<JsonElement> Objects(JsonElement array) =>
        array.ValueKind == JsonValueKind.Array ? array.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.Object) : [];
}
