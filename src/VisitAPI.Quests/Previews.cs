namespace VisitAPI.Quests;

/// 外观预览图：<模组db>\previews\<外观id>.png（jpg / jpeg / webp 也认）。BOT 外观选择器里只有 24 位 id 加名字、游戏里也没有缩略图，约定这个目录让作者自己放图；
/// BOT 的图也放这里、文件名用 bot 类型（previews\assault.png，小写单词和 24 位十六进制不会撞名）。没有图不是错误：界面画一个带首字的色块顶上。
public static class Previews
{
    public const string Dir = "previews";

    static readonly string[] Ext = [".png", ".jpg", ".jpeg", ".webp"];

    /// 这个模组已经放了图的外观 id（界面拿它决定画图还是画色块，省得每张都撞一次 404）。
    public static HashSet<string> Have(string modDb)
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var dir = Path.Combine(modDb, Dir);
        if (modDb.Length == 0 || !Directory.Exists(dir)) return set;
        foreach (var f in Directory.GetFiles(dir))
            if (Ext.Contains(Path.GetExtension(f).ToLowerInvariant()))
                set.Add(Path.GetFileNameWithoutExtension(f));
        return set;
    }

    /// 把 id 解成真实文件路径。⚠️ 只收裸 id、路径由服务端自己拼（带分隔符或 .. 的直接拒，见 SafeName），免得这个口子变成随便读硬盘。
    public static string? Resolve(string modDb, string id)
    {
        if (modDb.Length == 0 || string.IsNullOrWhiteSpace(id)) return null;
        if (!SafeName.Ok(id)) return null;
        foreach (var e in Ext)
        {
            var p = Path.Combine(modDb, Dir, id + e);
            if (File.Exists(p)) return p;
        }
        return null;
    }

    public static string Mime(string path) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".png" => "image/png",
        ".webp" => "image/webp",
        _ => "image/jpeg",
    };
}
