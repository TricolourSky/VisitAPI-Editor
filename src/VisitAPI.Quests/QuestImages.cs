using VisitAPI.Packs;

namespace VisitAPI.Quests;

/// 任务卡上那张图：SPT 自带的和作者自己库里的。⚠️ SPT 只自动伺服 SPT_Data\images 一处（服务端 ImageRouteImporter 写死），模组目录下的图要模组自己调
/// imageRouter.AddRoute 注册（VisitAPI-Server 注册自己各个包的图），不然进游戏一片空白；SPT 的路由键不带扩展名（任务 json 写 .jpg、盘上是 .png 照样对上）。
/// 任务库可以是内容包 <模组>\packs\<包>（图在包内 images\banners = 横幅、images\icons = 章节图标，路由是 /files/quest/icon、/files/quest/chapters_icon，映射在 PackLayout），
/// 也可以是老布局 <模组>\db（图在 <模组>\images\quest\<路由>）。
public static class QuestImages
{
    static readonly string[] Ext = [".png", ".jpg", ".jpeg", ".bmp"];
    /// 内容包的横幅 / 章节图标只认这三种（服务端 PackAssets 只伺服这三种）。
    static readonly string[] PackExt = [".png", ".jpg", ".jpeg"];

    /// SPT 自带的任务图标目录。
    public static string SptDir(string eftRoot) => eftRoot.Length == 0 ? ""
        : Path.Combine(eftRoot, "SPT_Runtime", "SPT_Data", "images", "quest", "icon");

    /// 任务库是不是一个内容包（上一层叫 packs）。
    public static bool IsPack(string questDb) => questDb.Length > 0
        && string.Equals(Directory.GetParent(Path.TrimEndingDirectorySeparator(questDb))?.Name, PackLayout.PacksDir, StringComparison.OrdinalIgnoreCase);

    /// 任务库所属的模组目录：包 → 上上层；老布局 → 上一层。
    public static string ModRoot(string questDb)
    {
        var parent = questDb.Length == 0 ? null : Directory.GetParent(Path.TrimEndingDirectorySeparator(questDb));
        if (parent == null) return "";
        return IsPack(questDb) ? parent.Parent?.FullName ?? "" : parent.FullName;
    }

    /// 图片区的根：包 → <包>\images；老布局 → <模组>\images\quest。
    public static string ImagesRoot(string questDb) => questDb.Length == 0 ? ""
        : IsPack(questDb) ? Path.Combine(questDb, "images") : Path.Combine(ModRoot(questDb), "images", "quest");

    /// 横幅格（路由 icon）：包里叫 banners，老布局是 images\quest\icon；界面显示和存新图都用它。
    public static string ModDir(string questDb) => questDb.Length == 0 ? ""
        : RouteDir(ImagesRoot(questDb), "icon") ?? Path.Combine(ImagesRoot(questDb), IsPack(questDb) ? PackLayout.FolderOf("icon") : "icon");

    /// 界面上怎么称呼这个库：包 → 「模组/包」，老布局 → 模组名。
    public static string ModName(string questDb)
    {
        if (questDb.Length == 0) return "";
        var mod = Path.GetFileName(Path.TrimEndingDirectorySeparator(ModRoot(questDb)));
        return IsPack(questDb) ? mod + "/" + Path.GetFileName(Path.TrimEndingDirectorySeparator(questDb)) : mod;
    }

    /// 这个库的图会不会由模组替作者注册上去（目前只有 VisitAPI-Server 会）。
    /// ⚠️ 认 DLL 不认目录名：为排加载顺序把目录改成 z_VisitAPI-Server 这类很常见，硬比目录名会平白冒出「你的图不会生效」的假警报；名字兜底给只有 db、还没编译出模组的时候。
    public static bool Registers(string questDb) => RegistersMod(ModRoot(questDb));

    public static bool RegistersMod(string modDir) => modDir.Length > 0
        && (File.Exists(Path.Combine(modDir, "VisitAPI-Server.dll"))
            || Path.GetFileName(Path.TrimEndingDirectorySeparator(modDir)).IndexOf("VisitAPI-Server", StringComparison.OrdinalIgnoreCase) >= 0);

    /// 一个图片格里的图（只看这一层）：内容包的格（pack）只列 png / jpg / jpeg，SPT 自带和老布局的连 .bmp。
    public static List<string> List(string dir, bool pack = false)
    {
        if (dir.Length == 0 || !Directory.Exists(dir)) return [];
        return Directory.GetFiles(dir)
            .Where(f => (pack ? PackExt : Ext).Contains(Path.GetExtension(f).ToLowerInvariant()))
            .Select(Path.GetFileName)
            .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
            .ToList()!;
    }

    /// 图片根是不是内容包的 images\：是的话只认 banners / icons 两格（游戏只读这两格，老名字 images\icon、images\quest\… 不读）。
    static bool InPack(string root) => Path.GetFileName(Path.TrimEndingDirectorySeparator(root)).Equals("images", StringComparison.OrdinalIgnoreCase)
        && IsPack(Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(root)) ?? "");

    /// 路由段 → 目录。内容包只认人话名（icon → banners、chapters_icon → icons）；SPT 和老布局先原名（icon / chapters_icon），再人话名，再 quest\原名。
    static string? RouteDir(string root, string route)
    {
        if (root.Length == 0) return null;
        var folder = PackLayout.FolderOf(route);
        string[] cands = !InPack(root) ? [Path.Combine(root, route), Path.Combine(root, folder), Path.Combine(root, "quest", route)]
            : folder.Equals(route, StringComparison.OrdinalIgnoreCase) ? [] : [Path.Combine(root, folder)];
        foreach (var cand in cands)
            if (Directory.Exists(cand) && !File.GetAttributes(cand).HasFlag(FileAttributes.ReparsePoint)) return cand;
        return null;
    }

    /// 列出 <路由>/<文件>：内容包只列 banners / icons 两格；别的按图片根下每个子目录（再加 quest\ 下一层）经 PackLayout 映射成路由段。
    public static List<string> Routes(string iconDir)
    {
        var root = iconDir.Length == 0 ? "" : Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(iconDir))!;
        if (!Directory.Exists(root)) return [];
        if (InPack(root))
            return new[] { "icon", "chapters_icon" }.SelectMany(r => List(RouteDir(root, r) ?? "", true).Select(f => r + "/" + f))
                .Order(StringComparer.OrdinalIgnoreCase).ToList();
        static IEnumerable<string> Dirs(string r) => Directory.GetDirectories(r).Where(d => !File.GetAttributes(d).HasFlag(FileAttributes.ReparsePoint));
        var dirs = Dirs(root).Where(d => !Path.GetFileName(d).Equals("quest", StringComparison.OrdinalIgnoreCase)).ToList();
        var quest = Path.Combine(root, "quest");
        if (Directory.Exists(quest) && !Path.GetFileName(root).Equals("quest", StringComparison.OrdinalIgnoreCase)) dirs.AddRange(Dirs(quest));
        return dirs.SelectMany(d => List(d).Select(f => PackLayout.RouteOf(Path.GetFileName(d)) + "/" + f))
            .Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase).ToList();
    }

    /// 把界面传来的东西还原成磁盘上的图：裸文件名或任务 json 里的 /files/quest/icon/xxx.png 都认。匹配照 SPT：截到第一个点再比
    /// （原版任务 json 写 .jpg、盘上是 .png，按全名找原版任务的图一张都预览不出来）。
    /// ⚠️ 只认单层文件名（带 .. 或分隔符的到不了这一步）：这个接口直接把字节吐出去，松一点就是任意读文件的洞。
    public static string? Resolve(string dir, string nameOrRef)
    {
        if (dir.Length == 0 || nameOrRef.Length == 0) return null;
        const string prefix = "/files/quest/";
        var name = nameOrRef.Replace('\\', '/');
        if (name.StartsWith(prefix, StringComparison.Ordinal)) name = name[prefix.Length..];
        var parts = name.Split('/');
        if (parts.Length > 2 || parts.Any(p => !SafeName.Ok(p))) return null;
        var root = Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(dir)) ?? "";
        if (parts.Length == 2) dir = RouteDir(root, parts[0]) ?? "";
        if (dir.Length == 0 || !Directory.Exists(dir) || File.GetAttributes(dir).HasFlag(FileAttributes.ReparsePoint)) return null;
        var stem = parts[^1].Split('.')[0];   // 每一段上面都过了 SafeName
        if (stem.Length == 0) return null;
        foreach (var e in InPack(root) ? PackExt : Ext)   // 内容包里的 .bmp 游戏不读，预览也不给
        {
            var full = Path.Combine(dir, stem + e);
            if (File.Exists(full)) return full;
        }
        return null;
    }

    /// 内容包里游戏不读的图：老名字的文件夹（images\icon、images\chapters_icon、images\quest\…）和 banners / icons 里的 .bmp，
    /// 回包内的相对路径（文件夹带 \ 结尾）；不是内容包回空。任务校验拿它点名。
    public static List<string> PackStray(string questDb)
    {
        var root = Path.Combine(questDb, "images");
        if (!IsPack(questDb) || !Directory.Exists(root)) return [];
        var stray = new[] { "icon", "chapters_icon", "quest" }.Where(d => Directory.Exists(Path.Combine(root, d))).Select(d => Path.Combine("images", d) + "\\").ToList();
        foreach (var dir in new[] { "banners", "icons" }.Select(d => Path.Combine(root, d)).Where(Directory.Exists))
            stray.AddRange(Directory.GetFiles(dir).Where(f => Path.GetExtension(f).Equals(".bmp", StringComparison.OrdinalIgnoreCase)).Select(f => Path.GetRelativePath(questDb, f)));
        return stray;
    }

    /// 先找作者自己库里的、再找 SPT 自带的：同名时作者的那张覆盖原版，和游戏里一致。
    public static string? ResolveAny(string eftRoot, string questDb, string nameOrRef) =>
        Resolve(ModDir(questDb), nameOrRef) ?? Resolve(SptDir(eftRoot), nameOrRef);

    public static string Mime(string name) => Path.GetExtension(name).ToLowerInvariant() switch
    {
        ".png" => "image/png",
        ".bmp" => "image/bmp",
        _ => "image/jpeg",
    };
}
