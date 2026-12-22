using VisitAPI.Packs;

namespace VisitAPI.Script;

/// 「从 4.1.6 导入」时连剧本用到的素材一起拷：4.1.6 剧本所在文件夹的 backgrounds\ / audio\ / choices\ → 内容包的 images\dialogue\ / audio\ / images\choices\（Dest）；
/// 用到哪些看 ScriptConvert.Used，视频连同源头有的同名海报一起拷（源头没有海报不算缺）。只新增、不覆盖（所以不走备份）：包里没有 → 拷；一模一样 → 跳过；
/// 不一样 → 不拷、列出来（留哪个作者自己定）；源头也没有 → 列出来（编译时照常警告）。名字拼出来跑出那几个子文件夹的（..\、盘符、`:` 数据流）一律不碰。
public static class ScriptAssets
{
    /// 素材清单。每一项都是 4.1.6 那边的「子文件夹/名字」（分隔符 /，如 `backgrounds/bg 03.png`）。
    /// 预览（Check）时 Copy = 要拷的；真拷（Apply）之后 Copy = 拷了的。
    public sealed class Plan
    {
        /// 要拷 / 拷了（包里原来没有）。
        public List<string> Copy { get; set; } = [];
        /// 包里已经有一模一样的，跳过。
        public List<string> Same { get; set; } = [];
        /// 包里有同名的、内容不一样：不覆盖，没拷。
        public List<string> Differ { get; set; } = [];
        /// 4.1.6 那边也没有这个文件。
        public List<string> Missing { get; set; } = [];
        /// 名字会跑出子文件夹（..\、带盘符、带冒号），不碰。
        public List<string> Bad { get; set; } = [];
        /// 读不动 / 拷不进去的（被别的程序占着、没权限）：「子文件夹/名字: 原因」。
        public List<string> Failed { get; set; } = [];
    }

    static readonly string[] StillExt = [".png", ".jpg", ".jpeg"];

    /// 只看不拷：每个用到的素材归到哪一类（导入前的预览）。
    public static Plan Check(string srcRoot, string dstRoot, IEnumerable<(string Folder, string Name)> used)
    {
        var plan = new Plan();
        foreach (var (folder, name) in Items(srcRoot, used))
        {
            var rel = folder + "/" + name.Replace('\\', '/');
            if (Where(srcRoot, dstRoot, folder, name) is not { } at) { plan.Bad.Add(rel); continue; }
            try
            {
                if (!File.Exists(at.From)) plan.Missing.Add(rel);
                else if (!File.Exists(at.To)) plan.Copy.Add(rel);
                else if (SameFile(at.From, at.To)) plan.Same.Add(rel);
                else plan.Differ.Add(rel);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { plan.Failed.Add($"{rel}: {e.Message}"); }
        }
        return plan;
    }

    /// 真拷：先照 Check 分好，再把「要拷」的一个个拷过去（CopyOne）。
    public static Plan Apply(string srcRoot, string dstRoot, IEnumerable<(string Folder, string Name)> used)
    {
        var plan = Check(srcRoot, dstRoot, used);
        var todo = plan.Copy;
        plan.Copy = [];
        foreach (var rel in todo)
        {
            var slash = rel.IndexOf('/');
            if (Where(srcRoot, dstRoot, rel[..slash], rel[(slash + 1)..]) is { } at) CopyOne(at.From, at.To, rel, plan);
        }
        return plan;
    }

    /// 拷一个，不覆盖：拷的那一刻目标冒出来了（别的程序刚放的），就按一样 / 不一样重新归类；拷不进去（没权限、被占着）记进 Failed。
    static void CopyOne(string from, string to, string rel, Plan plan)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(to)!);
            if (!File.Exists(to)) { File.Copy(from, to, false); plan.Copy.Add(rel); return; }
            if (SameFile(from, to)) plan.Same.Add(rel); else plan.Differ.Add(rel);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { plan.Failed.Add($"{rel}: {e.Message}"); }
    }

    /// 用到的素材去重（同一张背景用了几十次只算一次，名字不分大小写），视频后面跟上源头有的那张海报。
    static List<(string Folder, string Name)> Items(string srcRoot, IEnumerable<(string Folder, string Name)> used)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var list = new List<(string Folder, string Name)>();
        void Add(string folder, string name) { if (seen.Add(folder + "/" + name.Replace('\\', '/'))) list.Add((folder, name)); }
        foreach (var (folder, name) in used)
        {
            Add(folder, name);
            if (folder != "backgrounds" || !IsVideo(name)) continue;
            // ⚠️ 海报的找法要和编译器（NativeEmitter.StillFor）一样：只拿文件名（不带子文件夹）、在 backgrounds\ 顶层按 .png → .jpg → .jpeg 找第一张
            // （按视频的相对路径 sub/clip.png 找的话，拷过去编译器不认）。源头有哪张拷哪张，一张都没有不算缺（海报本来就可以不放）
            var stem = Path.GetFileNameWithoutExtension(name);
            foreach (var ext in StillExt)
                if (Where(srcRoot, srcRoot, folder, stem + ext) is { } at && File.Exists(at.From)) { Add(folder, stem + ext); break; }
        }
        return list;
    }

    static bool IsVideo(string name) =>
        name.EndsWith(".mp4", StringComparison.OrdinalIgnoreCase) || name.EndsWith(".webm", StringComparison.OrdinalIgnoreCase);

    /// 4.1.6 的素材文件夹 → 内容包里对应的文件夹。
    static string Dest(string folder) => folder switch
    {
        "backgrounds" => PackLayout.DialogueImages,
        "choices" => PackLayout.ChoiceImages,
        "audio" => PackLayout.Audio,
        _ => folder,
    };

    /// 源头和目标（内容包里，Dest）的完整路径；名字会跑出子文件夹（..\、绝对路径、盘符 / 冒号、控制字符）回 null。
    static (string From, string To)? Where(string srcRoot, string dstRoot, string folder, string name)
    {
        if (name.Length == 0 || Path.IsPathRooted(name) || name.Contains(':') || name.Any(char.IsControl)) return null;
        var srcDir = Path.Combine(srcRoot, folder);
        var dstDir = Path.Combine(dstRoot, Dest(folder));
        var from = Path.GetFullPath(Path.Combine(srcDir, name));
        var to = Path.GetFullPath(Path.Combine(dstDir, name));
        return Inside(from, srcDir) && Inside(to, dstDir) ? (from, to) : null;
    }

    static bool Inside(string full, string dir) =>
        full.StartsWith(Path.TrimEndingDirectorySeparator(Path.GetFullPath(dir)) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);

    /// 两个文件内容一不一样：先比大小，再一段一段比（视频几十 MB，不整个读进来）。
    static bool SameFile(string a, string b)
    {
        if (new FileInfo(a).Length != new FileInfo(b).Length) return false;
        using var fa = File.OpenRead(a);
        using var fb = File.OpenRead(b);
        var ba = new byte[81920];
        var bb = new byte[81920];
        while (true)
        {
            var na = fa.ReadAtLeast(ba, ba.Length, false);
            var nb = fb.ReadAtLeast(bb, bb.Length, false);
            if (na != nb || !ba.AsSpan(0, na).SequenceEqual(bb.AsSpan(0, nb))) return false;
            if (na == 0) return true;
        }
    }
}
