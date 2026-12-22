using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using VisitAPI.Packs;

namespace VisitAPI.Server;

/// 工作区 = 允许这个服务读写的根目录（剧本目录、任务库、内容库）。能改硬盘的本地服务光靠"端口是随机的"不算防护，所以两道闸：
/// ① 令牌：每次启动随机生成、塞进页面，所有 /api 都必须带上（恶意网页跨域读不到我们的 HTML，就拿不到令牌）；② 路径牢笼：任何路径都必须落在根之内，`..` 穿越一律拒绝。
public sealed class Workspace
{
    /// 剧本目录（工作区）：跟着任务库走，任务库是内容包时 = 包里的 scripts\，不是包时为空（见 FollowQuestDb）。
    public string Root { get; private set; } = "";
    public string Token { get; } = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
    public bool HasRoot => Root.Length > 0;

    /// 实际布局：
    /// <EFT>\SPT_Runtime\user\mods\VisitAPI-Server\packs\<包>  ← QuestDb（内容包；也可以是老布局的 <某个mod>\db），quests\ / locales\ …，
    ///                                                      剧本在 scripts\（Root），背景在 images\dialogue\、抉择图在 images\choices\、语音 / BGM 在 audio\
    /// <EFT>\SPT_Runtime\SPT_Data\database             ← SptData，物品表 / 地图表 / 商人表
    /// EftRoot 从 exe 自己的位置往上找，找不到再从任务库往上找（FindEft）：任务编辑对没装 VisitAPI 的人也该能用。
    public string EftRoot { get; private set; } = "";
    public string SptData => EftRoot.Length == 0 ? ""
        : Path.Combine(EftRoot, "SPT_Runtime", "SPT_Data", "database");

    /// SPT_Data 的只读视图（商人 / 地图 / 物品 / 文案表），任务、货架、BOT 服装三个页共用这一个。它不小（两份全局文案各 2.8MB + 物品表），
    /// 内部还按 tpl 建了名字表、图标表，按 bot 类型缓存了原版服装池。
    /// 按路径缓存，换了游戏目录才重建；每次取都 Refresh 一下（盘上变了就把它内部的表清掉重读；3 秒内刚查过就不再列目录）。
    /// 请求本来就一次只处理一个（FileApi 的排队闸门），不用加锁；路径和实例放同一个字段里整体换掉，免得两者配错对。
    public Quests.SptData Spt()
    {
        if (_spt is { } c && c.Path == SptData) { c.Data.Refresh(); return c.Data; }
        var made = (Path: SptData, Data: new Quests.SptData(SptData));
        made.Data.Refresh();
        _spt = made;
        return made.Data;
    }
    (string Path, Quests.SptData Data)? _spt;

    /// 任务库的落脚点，可以由用户随便指：SPT 本身没有"把 json 丢进某个目录就会加载"的机制，是各家 mod 自己的加载器读自己的目录
    /// （VisitAPI-Server 只读 `packs\<包>\` 里的内容包，老布局 `db\quests` 不读），给哪个 mod 写任务就存到哪个 mod 下面。
    public string QuestDb { get; private set; } = "";
    public bool HasQuestDb => QuestDb.Length > 0 && Directory.Exists(QuestDb);

    /// 内容库：BOT 外观和商人货架住的模组 db 目录。不和 QuestDb 共用：两者未必是同一个模组（作者可能给 A 模组写任务、同时编 B 模组的商人），
    /// 共用的话切内容库会把任务库一起拖走。来源：命令行 --mods= > 记住的 > 自动探测（Quests.ModLooks.ScanRoots；1 个直接用，0 个或 2 个以上交给界面挑）。
    public string ModDb { get; private set; } = "";
    public bool HasModDb => ModDb.Length > 0 && Directory.Exists(ModDb);

    public List<Quests.ModRoot> ScanModRoots() => Quests.ModLooks.ScanRoots(EftRoot);

    /// 打开工程：任务库和内容库两个目录都在、读得动才一起换上，剧本目录跟着任务库走。
    public bool OpenProject(string quests, string mods)
    {
        try
        {
            var paths = new[] { quests, mods }.Select(Path.GetFullPath).ToArray();
            if (paths.Any(p => !Directory.Exists(p))) return false;
            foreach (var path in paths) _ = Directory.EnumerateFileSystemEntries(path).FirstOrDefault();
            QuestDb = paths[0]; ModDb = paths[1];
            FollowQuestDb();
            RootsChanged();
            return true;
        }
        catch { return false; }
    }

    /// 手填路径允许新建几层：<模组>\db 两层是「从零开一个新模组」的正常起点；再深多半是打错了盘符/目录名，
    /// 不该在别处凭空建一棵树再把库指过去、之后的保存全落错地方。盘符不存在也算不能建。
    static bool CanCreate(string full)
    {
        var d = full; var n = 0;
        while (d != null && !Directory.Exists(d)) { n++; d = Path.GetDirectoryName(d); }
        return d != null && n <= 2;   // 最多新建两层（<模组>\db）
    }

    public bool SetModDb(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return false;
        try
        {
            var full = Path.GetFullPath(path);
            if (!CanCreate(full)) return false;
            Directory.CreateDirectory(full);          // 指到一个还不存在的目录＝从零开一个新模组（最多新建两层）
            ModDb = full;
            RootsChanged();
            return true;
        }
        catch (Exception e) { Program.Log($"服装·货架库用不了 / outfit & assort library unusable: {path} — {e.Message}"); return false; }
    }

    /// 把路径钉死在内容库里。和 Resolve 同一套牢笼（Inside），只是根不同。
    public string? ResolveMod(string relative) => HasModDb ? Inside(ModDb, relative) : null;

    /// 从某个目录一路往上找 EFT 根（含 SPT_Runtime 或 BepInEx 的那一层）。
    static string FindEftFrom(string start)
    {
        for (var d = new DirectoryInfo(start); d != null; d = d.Parent)
            if (Directory.Exists(Path.Combine(d.FullName, "SPT_Runtime")) ||
                Directory.Exists(Path.Combine(d.FullName, "BepInEx")))
                return d.FullName;
        return "";
    }

    /// 认游戏根：exe 在游戏目录里就能认出来，认不出再从任务库往上找。
    void FindEft()
    {
        EftRoot = FindEftFrom(AppContext.BaseDirectory);
        if (EftRoot.Length == 0 && QuestDb.Length > 0) EftRoot = FindEftFrom(QuestDb);
    }

    /// 剧本目录跟着任务库定：内容包 → 包里的 scripts\（没有就建），不是包 → 空；顺手重认游戏根。
    internal void FollowQuestDb()
    {
        Root = "";
        if (QuestDb.Length > 0 && Quests.QuestImages.IsPack(QuestDb))
            try
            {
                var dir = Path.Combine(QuestDb, PackLayout.Scripts);
                Directory.CreateDirectory(dir);
                Root = dir;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                Program.Log($"剧本目录建不出来，当没有剧本目录 / could not create the scripts folder, going on without one: {Path.Combine(QuestDb, PackLayout.Scripts)} — {e.Message}");
            }
        FindEft();
    }

    /// 扫出所有"看起来能放任务"的目录：`SPT_Runtime\user\mods\*\db`，以及内容包 `mods\*\packs\*`（每个包单独一行，标成「模组/包」）。
    /// 已经有 quests 子目录的排前面 —— 那些是确实在用这套约定的 mod；同一模组里老 db 排在包前面。
    public List<(string Path, bool HasQuests, string Mod)> ScanQuestRoots()
    {
        var found = new List<(string, bool, string)>();
        if (EftRoot.Length == 0) return found;
        var mods = Path.Combine(EftRoot, "SPT_Runtime", "user", "mods");
        if (!Directory.Exists(mods)) return found;
        foreach (var m in Directory.GetDirectories(mods).OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
        {
            var name = Path.GetFileName(m);
            var db = Path.Combine(m, "db");
            if (Directory.Exists(db)) found.Add((db, Directory.Exists(Path.Combine(db, "quests")), name));
            var packs = Path.Combine(m, PackLayout.PacksDir);
            if (!Directory.Exists(packs)) continue;
            foreach (var p in Directory.GetDirectories(packs).OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
                found.Add((p, Directory.Exists(Path.Combine(p, "quests")), name + "/" + Path.GetFileName(p)));
        }
        return found.OrderByDescending(x => x.Item2).ToList();
    }

    /// 指定任务库。目录不存在就建出来（连 quests / locales 一起），作者能从零开一个新 mod 的任务。
    /// 指到 packs\<包> 的就是一个内容包：再补 images\banners、images\icons、剧本 / 素材那几个文件夹（scripts、images\dialogue、images\choices、audio）
    /// 和一份最小的 pack.json（名字 = 文件夹、版本 1.0.0）。剧本目录跟着换（FollowQuestDb）。
    /// ⚠️ 不写 requires：写成「~编辑器自己的版本」的话，编辑器单独升一版而 VisitAPI 还是旧版时，VisitAPI 就报这个包要求的版本不满足。
    public bool SetQuestDb(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return false;
        try
        {
            var full = Path.GetFullPath(path);
            if (!CanCreate(full)) return false;       // 同 SetModDb：最多新建 <模组>\db 两层，打错的路径别在别处建树
            Directory.CreateDirectory(Path.Combine(full, "quests"));
            Directory.CreateDirectory(Path.Combine(full, "locales"));
            if (Quests.QuestImages.IsPack(full))
            {
                foreach (var d in new[] { Path.Combine("images", PackLayout.FolderOf("icon")), Path.Combine("images", PackLayout.FolderOf("chapters_icon")),
                                          PackLayout.Scripts, PackLayout.DialogueImages, PackLayout.ChoiceImages, PackLayout.Audio })
                    Directory.CreateDirectory(Path.Combine(full, d));
                var pj = Path.Combine(full, PackLayout.PackJson);
                if (!File.Exists(pj))
                {
                    var name = JsonSerializer.Serialize(Path.GetFileName(Path.TrimEndingDirectorySeparator(full)));
                    File.WriteAllText(pj, "{\n  \"name\": " + name + ",\n  \"version\": \"1.0.0\",\n  \"author\": \"\",\n  \"description\": { \"ch\": \"\", \"en\": \"\" }\n}\n", new UTF8Encoding(false));
                }
            }
            QuestDb = full;
            FollowQuestDb();
            RootsChanged();
            return true;
        }
        catch (Exception e) { Program.Log($"任务库用不了 / quest library unusable: {path} — {e.Message}"); return false; }
    }

    /// 把路径钉死在任务库里。和 Resolve 同一套牢笼（Inside），只是根不同。
    public string? ResolveQuest(string relative) => HasQuestDb ? Inside(QuestDb, relative) : null;

    /// 记住上次用的目录：数据文件夹里的 visitapi-editor.txt（见 AppFolder）。放服务端而不是浏览器 localStorage——清一次浏览器数据就没了。
    static string ConfigPath => AppFolder.ConfigPath;

    /// 作者手动确认过"我知道有这个商人"的 id：给还没装、或还没适配当前 SPT 版本的商人 mod 写任务是正常作法，
    /// 没有这个出口那几条 unknown_trader 永远消不掉，久而久之作者就学会无视所有警告了。
    public HashSet<string> KnownTraders { get; } = new(StringComparer.OrdinalIgnoreCase);

    public void AckTrader(string id, bool on)
    {
        lock (_prefsLock)
        {
            if (on) KnownTraders.Add(id); else KnownTraders.Remove(id);
            Save();
        }
    }

    /// 界面偏好（语言 / 主题 / 指针开关 / 引导看过没 / 源码窗位置）。不放浏览器 localStorage：端口每次启动随机挑，浏览器按「地址+端口」隔离存储，
    /// 端口一换上次存的全部作废；正本落在 visitapi-editor.txt 的 pref.* 行，页面下发时整包注进 window.PREFS（见 Program.Ui），打开瞬间就有、不闪错主题。
    /// ⚠️ 只能经 Pref / PrefsJson / SetPref 碰它，三个都拿 _prefsLock：窗口线程开窗时读、关窗时写（EditorWindow），/ui/*.html 也不在请求的排队锁里，
    /// 直接读写这个字典会「集合被改」或两边同时写 visitapi-editor.txt。（LoadRemembered 是启动时、服务开起来之前读的，只有一个线程，不用锁。）
    Dictionary<string, string> Prefs { get; } = new(StringComparer.Ordinal);

    /// 偏好、记住的商人和 visitapi-editor.txt 的那一把锁（见 Prefs）。
    readonly object _prefsLock = new();

    /// 一个偏好的值；没有回 null。
    public string? Pref(string key) { lock (_prefsLock) return Prefs.TryGetValue(key, out var v) ? v : null; }

    /// 全部偏好拼成 JSON（页面下发时注进 window.PREFS，见 Program.Ui）。
    public string PrefsJson() { lock (_prefsLock) return JsonSerializer.Serialize(Prefs); }

    /// 存一个偏好；值给空串＝删掉。键收得很紧、值不许换行——这文件是按行解析的。
    public bool SetPref(string key, string value)
    {
        if (!System.Text.RegularExpressions.Regex.IsMatch(key ?? "", @"\A[a-z][a-z0-9._-]{0,40}\z")) return false;
        value ??= "";
        if (value.Length > 500 || value.Contains('\r') || value.Contains('\n')) return false;
        lock (_prefsLock)
        {
            if (value.Length == 0) Prefs.Remove(key!); else Prefs[key!] = value;
            Save();
        }
        return true;
    }

    /// 任务库、内容库、记住的商人、偏好写回 visitapi-editor.txt（剧本目录跟着任务库走，不写；落盘见 WriteConfig）。拿 _prefsLock：窗口线程关窗时也会走到这里。
    void Save()
    {
        lock (_prefsLock)
        {
            try
            {
                var lines = new List<string>();
                if (QuestDb.Length > 0) lines.Add("quests=" + QuestDb);
                if (ModDb.Length > 0) lines.Add("mods=" + ModDb);
                foreach (var t in KnownTraders) lines.Add("trader=" + t);
                foreach (var (k, v) in Prefs) lines.Add("pref." + k + "=" + v);
                WriteConfig(string.Join(Environment.NewLine, lines) + Environment.NewLine);
            }
            catch { /* 记不住不算致命，下次再填一遍 */ }
        }
    }

    /// 设置文件落盘（照原文件的 BOM / 换行）：和盘上一样就什么都不动；变了先把盘上那份留成旁边的 .txt.bak，两样进同一批（先写临时文件再换上、一起成功或一起退回），都不进备份树。
    static void WriteConfig(string text)
    {
        var path = ConfigPath;
        var after = Quests.TextFile.Bytes(path, text);
        var before = File.Exists(path) ? File.ReadAllBytes(path) : null;
        if (before != null && before.AsSpan().SequenceEqual(after)) return;
        var batch = new Quests.FileBatch();
        if (before != null) batch.BytesNoBackup(path + ".bak", before);
        batch.BytesNoBackup(path, after);
        batch.Commit();
    }

    /// 换了目录：记下来，再把新目录里老版本留下的 .bak 搬进备份文件夹（见 BackupApi.Adopt）。
    void RootsChanged()
    {
        Save();
        BackupApi.Adopt(this);
    }

    /// 读回上次记住的任务库、内容库、商人和偏好（只改内存，不落盘：边读边写会把还没读到的行冲掉）。
    /// 老版本写的工作区（root= 行、或者老格式那一行光秃秃的路径）读到就忽略：剧本目录跟着任务库走。
    public void LoadRemembered()
    {
        try
        {
            if (!File.Exists(ConfigPath)) return;
            foreach (var raw in File.ReadAllLines(ConfigPath))
            {
                var line = raw.Trim();
                if (line.Length == 0) continue;
                var i = line.IndexOf('=');
                var key = i < 0 ? "root" : line.Substring(0, i).Trim().ToLowerInvariant();
                var val = i < 0 ? line : line.Substring(i + 1).Trim();
                if (key == "quests" && Directory.Exists(val)) QuestDb = Path.GetFullPath(val);
                else if (key == "mods" && Directory.Exists(val)) ModDb = Path.GetFullPath(val);
                else if (key == "trader" && val.Length > 0) KnownTraders.Add(val);
                else if (key.StartsWith("pref.") && key.Length > 5 && val.Length > 0) Prefs[key.Substring(5)] = val;
            }
        }
        catch { /* 读不出来就当没记过 */ }
    }

    /// 把外面传进来的路径钉死在 Root 里；越界或不存在的根一律返回 null。
    public string? Resolve(string relative) => HasRoot ? Inside(Root, relative) : null;

    /// 路径牢笼，三个根（工作区 / 任务库 / 内容库）共用：relative 拼到 root 下面，落在根里（含根本身）才回完整路径，
    /// `..` 越界、换了盘符的一律 null。路径里混进 \0 之类的非法字符 GetFullPath 会抛 ArgumentException → 500；越界和非法一视同仁给 null。
    static string? Inside(string root, string relative)
    {
        string dir, full;
        try
        {
            dir = Path.GetFullPath(root);
            full = Path.GetFullPath(Path.Combine(dir, relative ?? ""));
        }
        catch { return null; }
        var bare = dir.TrimEnd(Path.DirectorySeparatorChar);
        return full == bare || full.StartsWith(bare + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) ? full : null;
    }
}
