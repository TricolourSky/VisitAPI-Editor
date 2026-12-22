namespace VisitAPI.Server;

/// 编辑器自己的数据文件夹（设置、日志、备份；游戏根目录里只留 exe）：%LOCALAPPDATA%\VisitAPI Editor\<exe 所在文件夹按完整路径分层>\。
static class AppFolder
{
    /// 老版本放在 exe 旁边的备份文件夹。
    const string OldTree = "visitapi-editor-backups";

    /// 数据文件夹：根（DataRoot）下面接 exe 所在文件夹的分层（D:\SPT5.0 → D\SPT5.0，和备份同一套，见 Quests.Backups.Layer）。
    public static readonly string Dir = Path.Combine(DataRoot(), Quests.Backups.Layer(AppContext.BaseDirectory));

    /// 设置（上一版是旁边的 .bak）。
    public static string ConfigPath => Path.Combine(Dir, "visitapi-editor.txt");

    /// 这一次的日志。
    public static string LogPath => Path.Combine(Dir, "visitapi-editor.log");

    /// 上一次的日志。
    public static string PrevLogPath => Path.Combine(Dir, "visitapi-editor.prev.log");

    /// 备份根（没设 VISITAPI_EDITOR_BACKUPS 时，见 Program.CheckBackupRoot）。
    public static string BackupsDir => Path.Combine(Dir, "backups");

    /// 所有游戏目录共用的根：测试用 VISITAPI_EDITOR_DATA 指走，否则 %LOCALAPPDATA%\VisitAPI Editor。窗口的 WebView2\ 一直在 %LOCALAPPDATA%\VisitAPI Editor 下面（EditorWindow.Boot），不跟着 VISITAPI_EDITOR_DATA 走。
    static string DataRoot()
    {
        var env = Environment.GetEnvironmentVariable("VISITAPI_EDITOR_DATA");
        return string.IsNullOrWhiteSpace(env)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VisitAPI Editor")
            : Path.GetFullPath(env);
    }

    /// 老版本留在 exe 旁边的设置 / 设置的上一版 / 日志 / 备份搬进数据文件夹（每次启动、写日志之前查一遍）；回要写进日志的几句，没东西可搬回空的。
    public static List<string> Adopt()
    {
        var t = new Tally();
        try
        {
            var old = AppContext.BaseDirectory;
            var tree = Path.Combine(old, OldTree);
            var treeBak = Path.Combine(tree, Quests.Backups.Layer(old), "visitapi-editor.txt.bak");
            if (MoveOne(Path.Combine(old, "visitapi-editor.txt"), ConfigPath, t)) t.Settings++;
            foreach (var bak in new[] { treeBak, Path.Combine(old, "visitapi-editor.txt.bak") })   // 老备份树里那份优先
                if (MoveOne(bak, ConfigPath + ".bak", t)) t.Prev++;
            OldLogs(old, t);
            Tree(tree, treeBak, t);
        }
        catch (Exception e) { t.Error = e.Message; }
        return t.Lines();
    }

    /// 搬一个文件、不覆盖：新位置已有同名的 = 撞名，老的留着；搬不动（被占用、没权限）= 留着下次再搬。跨盘的 Move 是「拷 + 删」：原件没删掉就把拷过去的删掉，也算搬不动。
    static bool MoveOne(string from, string to, Tally t)
    {
        if (!File.Exists(from)) return false;
        if (File.Exists(to)) { t.Clash.Add(from); return false; }
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(to)!);
            File.Move(from, to);
            if (!File.Exists(from)) return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        if (File.Exists(from) && File.Exists(to)) try { File.Delete(to); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        t.Busy.Add(from);
        return false;
    }

    /// exe 旁的旧日志一律清掉：.log 在数据文件夹还没有日志时搬过去（随后 LogStart 把它轮换成「上次的日志」），已经有就删；.prev.log 一律删。
    static void OldLogs(string old, Tally t)
    {
        var log = Path.Combine(old, "visitapi-editor.log");
        if (File.Exists(log) && !File.Exists(LogPath)) { if (MoveOne(log, LogPath, t)) t.Logs++; }
        else Drop(log, t);
        Drop(Path.Combine(old, "visitapi-editor.prev.log"), t);
    }

    /// 删一个旧文件（不在就算了）；删不掉的留着下次再删。
    static void Drop(string path, Tally t)
    {
        if (!File.Exists(path)) return;
        try { File.Delete(path); t.Logs++; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { t.Busy.Add(path); }
    }

    /// 老备份树 visitapi-editor-backups\** 一个文件一个文件搬进 backups\**（相对路径不变；跨盘 Directory.Move 不行），设置的上一版那份（skip）不在这里搬；搬空的文件夹删掉。
    static void Tree(string tree, string skip, Tally t)
    {
        if (!Directory.Exists(tree)) return;
        var files = Directory.EnumerateFiles(tree, "*", Walk).ToList();
        foreach (var f in files)
            if (!f.Equals(skip, StringComparison.OrdinalIgnoreCase) && MoveOne(f, Path.Combine(BackupsDir, Path.GetRelativePath(tree, f)), t)) t.Backups++;
        DropEmpty(tree);
    }

    /// 走老备份树的规矩：往下走、读不动的跳过、隐藏的也算，链接（目录联接）不进去也不搬。
    static readonly EnumerationOptions Walk = new() { RecurseSubdirectories = true, IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint };

    /// 从下往上删空文件夹，只删空的（dir 自己空了也删）。
    static void DropEmpty(string dir)
    {
        foreach (var d in Directory.GetDirectories(dir, "*", new EnumerationOptions { AttributesToSkip = FileAttributes.ReparsePoint })) DropEmpty(d);
        try { if (!Directory.EnumerateFileSystemEntries(dir).Any()) Directory.Delete(dir); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    /// 一次搬家的账：搬成了几样、撞名留下的、搬不动的。
    sealed class Tally
    {
        public int Settings, Prev, Backups, Logs;
        public readonly List<string> Clash = [], Busy = [];
        public string? Error;

        /// 写进日志的几句（中英双语）；什么都没动回空的。
        public List<string> Lines()
        {
            var r = new List<string>();
            if (Settings > 0) r.Add($"设置已从 exe 旁边搬进数据文件夹 / Settings moved from next to the exe into the data folder: {ConfigPath}");
            if (Prev > 0) r.Add($"设置的上一版也搬过来了 / The previous settings moved too: {ConfigPath}.bak");
            if (Backups > 0) r.Add($"备份搬过来 {Backups} 份 / {Backups} backup file(s) moved: {BackupsDir}");
            if (Logs > 0) r.Add($"exe 旁边的旧日志清掉了 {Logs} 个 / {Logs} old log file(s) next to the exe cleared");
            if (Clash.Count > 0) r.Add($"数据文件夹里已经有同名的，没覆盖，老的留在原地（{Clash.Count} 个）/ Already in the data folder, not overwritten; the old ones stay where they are ({Clash.Count}): {Names(Clash)}");
            if (Busy.Count > 0) r.Add($"搬不动（被占用或没权限），留在原地，下次启动再搬（{Busy.Count} 个）/ Could not be moved (in use or no permission); left where they are for the next start ({Busy.Count}): {Names(Busy)}");
            if (Error != null) r.Add($"搬家中途出错，剩下的下次启动再搬 / Moving stopped halfway; the rest moves on the next start: {Error}");
            return r;
        }

        /// 点名：前五个，多的写总数。
        static string Names(List<string> l) => string.Join(", ", l.Take(5)) + (l.Count > 5 ? $" …（共 {l.Count} 个 / {l.Count} in all）" : "");
    }
}
