using System.Text;
using System.Text.Json;
using VisitAPI.Compiler;

namespace VisitAPI.Script;

/// 读盘：剧本和它旁边的译文。写盘不在这里（编辑器统一走 FileBatch：先备份、失败回滚）。
public static class ScriptFiles
{
    /// 内容包里手写的 json（任务、hints、npcs）一律宽松读：允许尾逗号和注释，同编译器。
    internal static readonly JsonDocumentOptions LenientJson = new() { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip };

    /// 手写 json（任务、hints、npcs）的字节，去掉开头的 UTF-8 BOM：JsonDocument.Parse(byte[]) 见到 BOM 就抛，记事本、PowerShell 5.1 存的常带。
    internal static byte[] Json(string path)
    {
        var b = File.ReadAllBytes(path);
        return b.Length >= 3 && b[0] == 0xEF && b[1] == 0xBB && b[2] == 0xBF ? b[3..] : b;
    }

    /// 剧本 / 译文的原文：去掉开头的 BOM，换行归一成 \n（\r\n 和老 Mac 的单个 \r 都算）。
    /// ⚠️ 整份读、只读文件头（Trader）都走这里：两处归一法不一样，老 Mac 换行的剧本会读得出模型、却在商人名单里认不出 trader 行。
    internal static string Clean(string text) => text.TrimStart((char)0xFEFF).Replace("\r\n", "\n").Replace('\r', '\n');

    /// 剧本旁边的 `<名字>.<语言>.loc`（`a.b.en.loc` 不算 `a` 的，认法见 LocLang）。
    public static List<(string Lang, string Path)> Locs(string dlgPath)
    {
        var full = Path.GetFullPath(dlgPath);
        var dir = Path.GetDirectoryName(full) ?? ".";
        var stem = Path.GetFileNameWithoutExtension(full);
        if (!Directory.Exists(dir)) return [];
        return Directory.GetFiles(dir, stem + ".*.loc")
            .Select(f => (Lang: LocLang(Path.GetFileName(f), stem) ?? "", Path: f))
            .Where(x => x.Lang.Length > 0)
            .OrderBy(x => x.Lang, StringComparer.OrdinalIgnoreCase).ToList();
    }

    /// 文件名是不是剧本 stem 的一份译文 `<stem>.<语言>.loc`：是就回语言，不是回 null（`a.b.en.loc` 不算 `a` 的）。
    /// 现役（Locs）和备份根里的 `.loc.bak`（Backups.ScriptMembers，整捆备份）用同一个认法。
    public static string? LocLang(string fileName, string stem)
    {
        if (!fileName.EndsWith(".loc", StringComparison.OrdinalIgnoreCase)) return null;
        var bare = Path.GetFileNameWithoutExtension(fileName);
        if (!Path.GetFileNameWithoutExtension(bare).Equals(stem, StringComparison.OrdinalIgnoreCase)) return null;
        var lang = Path.GetExtension(bare).TrimStart('.');
        return lang.Length > 0 ? lang : null;
    }

    public static string LocPath(string dlgPath, string lang)
    {
        var full = Path.GetFullPath(dlgPath);
        return Path.Combine(Path.GetDirectoryName(full) ?? ".", Path.GetFileNameWithoutExtension(full) + "." + lang + ".loc");
    }

    /// 这份剧本连同它的 .loc 一共几个文件（乐观锁按这一捆算：只改了译文也算「别处改过」）。
    public static List<string> Bundle(string dlgPath) => [Path.GetFullPath(dlgPath), .. Locs(dlgPath).Select(x => x.Path)];

    public static string Text(string path) => Encoding.UTF8.GetString(File.ReadAllBytes(path));

    /// 剧本 + 译文 → 页面模型。.loc 读不动的行（没有等号之类）记进 Warn。先读各 .loc、再读 .dlg。
    public static SDoc Load(string dlgPath) =>
        Load(Locs(dlgPath).Select(x => (x.Lang, Path.GetFileName(x.Path), Text(x.Path))).ToList(), Text(dlgPath), Path.GetFileNameWithoutExtension(dlgPath));

    /// 剧本原文 + 各 .loc 原文（语言、文件名、原文）→ 页面模型。盘上的剧本走上面那个；4.1.6 剧本转换后的预览（ScriptConvert.Preview）
    /// 文字还在内存里、没落盘，也走这里 —— 预览看到的就是转换之后打开它看到的样子。
    public static SDoc Load(IReadOnlyList<(string Lang, string Name, string Text)> locs, string dlgText, string stem)
    {
        var rows = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        var heads = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        var texts = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        var warn = new List<string>();
        foreach (var (lang, name, text) in locs)
        {
            var lines = Clean(text).Split('\n');
            rows[lang] = LocFiles.Parse(lines, name, warn);
            var h = LocWrite.HeadOf(lines);
            if (h != null) heads[lang] = h;
            texts[lang] = lines;
        }
        var sd = ScriptRead.Read(dlgText, stem, rows, heads);
        sd.Warn.AddRange(warn);
        // 怎么算「写得回去」要看模型：每句现在的原文、有哪些节点
        var source = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var r in LocWrite.Rows(sd)) source.TryAdd(r.Key, r.Text);
        var nodes = sd.Nodes.Select(x => x.Name).ToHashSet(StringComparer.Ordinal);
        // 只能看的剧本（旧写法、锁住的）存不了，什么都不会丢；它的模型是残的、键号对不上，硬数会把编辑器写的「# 原文」都当成手写的
        var counts = !sd.Old && sd.Locked.Count == 0;
        foreach (var (lang, lines) in texts)
        {
            if (lines.FirstOrDefault(l => l.TrimStart().StartsWith(LocWrite.KeepHeadStart, StringComparison.Ordinal)) is { } kh) sd.LocKeepHead[lang] = kh;
            if (!counts) continue;
            var shift = new List<SShift>();
            if (Dropped(lines, heads.GetValueOrDefault(lang)?.Count ?? 0, source, nodes, shift) is > 0 and var n) sd.LocDrop[lang] = n;
            if (shift.Count > 0) sd.LocShift[lang] = shift;
        }
        return sd;
    }

    /// 一份 .loc 里存盘写不回去的行数（LocWrite 只写开头的说明、节点小标题、每句上面那行「# 原文」和译文、末尾对不上的译文）：
    /// 手写的注释和小标题、没有等号的行、重复的键、空的译文（`A.2 =`，连同它上面那行），还有紧贴在译文上面、却不是「# 这一句现在的原文」的那行注释
    /// （译者最常把备注写在这里）。紧贴在译文上面、正好是本剧本里另一句原文的那行不算在这里，单独记进 shift（可能错位，见 Shifted）。
    static int Dropped(string[] lines, int head, Dictionary<string, string> source, HashSet<string> nodes, List<SShift> shift)
    {
        var n = 0;
        var keys = new HashSet<string>(StringComparer.Ordinal);
        var known = source.Values.Where(t => t.Length > 0).Select(t => ("# " + t).Trim()).ToHashSet(StringComparer.Ordinal);
        for (var i = head; i < lines.Length; i++)
        {
            var s = lines[i].Trim();
            if (s.Length == 0 || Heading(s, nodes)) continue;
            if (s.StartsWith('#'))
            {
                var next = i + 1 < lines.Length ? lines[i + 1].Trim() : "";
                if (Generated(s, next, source)) continue;
                if (Shifted(s, next, source, known) is { } sh) shift.Add(sh); else n++;
                continue;
            }
            var eq = s.IndexOf('=');
            if (eq <= 0 || !keys.Add(s[..eq].Trim()) || s[(eq + 1)..].Trim().Length == 0) n++;
        }
        return n;
    }

    /// 可能错位：紧贴在一句译文上面的那行注释不是这一句现在的原文，却正好是本剧本里另一句的原文（known = 每句原文写成「# 原文」的样子）——
    /// 多半是 .loc 和 .dlg 差了一代（插过 / 删过句子的节点整体错一句）。只认这一种：译者手写的备注不会正好是另一句的原文，照样算写不回去的注释。
    /// 回这一句（键、记的原文、现在的原文），不是就回 null。
    static SShift? Shifted(string comment, string next, Dictionary<string, string> source, HashSet<string> known)
    {
        var eq = next.IndexOf('=');
        if (next.StartsWith('#') || eq <= 0 || next[(eq + 1)..].Trim().Length == 0 || !known.Contains(comment)) return null;
        var key = next[..eq].Trim();
        return source.TryGetValue(key, out var now) ? new SShift { Key = key, Was = comment[1..].Trim(), Now = now } : null;
    }

    /// 编辑器自己写的小标题：`# ── 节点名 ──`（节点还在）、「对不上的译文」那一段的标题
    static bool Heading(string s, HashSet<string> nodes) =>
        s.StartsWith(LocWrite.KeepHeadStart, StringComparison.Ordinal)
        || (s.StartsWith("# ── ", StringComparison.Ordinal) && s.EndsWith(" ──", StringComparison.Ordinal) && s.Length > 8 && nodes.Contains(s[5..^3]));

    /// 编辑器自己写的「# 原文」：下一行是这一句的译文（有字），注释正好是这一句现在的原文
    static bool Generated(string comment, string next, Dictionary<string, string> source)
    {
        var eq = next.IndexOf('=');
        if (next.StartsWith('#') || eq <= 0 || next[(eq + 1)..].Trim().Length == 0) return false;
        return source.TryGetValue(next[..eq].Trim(), out var text) && comment == ("# " + text).Trim();
    }

    /// 只看文件头的 `trader 名字 id`（商人名单用，不读译文）。4.1 的旧写法、没写 trader 行的回 null。
    public static (string Id, string Name)? Trader(string dlgPath)
    {
        var d = Head(dlgPath);
        return d.TraderLine > 0 ? (d.TraderId, d.TraderName) : null;
    }

    /// 只看文件头：是不是加话剧本（`addon`：嵌在原版商人入口页上，没有「访问」按钮）。
    public static bool IsAddon(string dlgPath) => Head(dlgPath).Addon;

    /// 第一个节点之前的那几行读成文档（不读译文）
    static DlgDocument Head(string dlgPath) =>
        new DlgParser().Parse(Path.GetFileNameWithoutExtension(dlgPath), Clean(Text(dlgPath)).Split('\n').TakeWhile(l => !l.StartsWith('<')).ToList());
}
