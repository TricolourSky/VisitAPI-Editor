namespace VisitAPI.Quests;

/// <summary>
/// 覆盖 / 删除前留的那一份备份放在哪（SORA 10-26：别在模组文件夹里留一堆 .bak，备份到程序里）。
/// 统一收进编辑器 exe 旁边的 <c>visitapi-editor-backups\</c>，按原文件的完整路径分层、盘符当第一层：
/// <c>D:\SPT\…\quests\a.json</c> 的备份是 <c>visitapi-editor-backups\D\SPT\…\quests\a.json.bak</c>，
/// 两个模组里同名的 assort.json 不会撞。规矩没变：每个文件只留上一版，还原＝和现役对调（见 BackupApi）。
///
/// ⚠️ 不能再借 <c>File.Replace</c> 的第三个参数顺手留备份：备份和原文件不在同一个盘时，它会把备份直接删掉
/// （编辑器在 C 盘、模组在 D 盘就是这样）。所以一律先 <see cref="Put"/> 写好备份，再替换原文件（见 FileBatch）。
/// </summary>
public static class Backups
{
    /// <summary>备份根。测试脚本用环境变量 VISITAPI_EDITOR_BACKUPS 把它关进 FakeEFT（见 Program.Main）。</summary>
    public static string Root { get; set; } = Path.Combine(AppContext.BaseDirectory, "visitapi-editor-backups");

    /// <summary>某个目录在备份根下对应的目录：<c>D:\</c> → <c>D</c>，<c>\\server\share</c> → <c>server_share</c>。</summary>
    public static string DirOf(string dir)
    {
        var full = Path.GetFullPath(dir);
        var drive = Path.GetPathRoot(full) ?? "";
        var head = string.Join("_", drive.Split(['\\', '/', ':'], StringSplitOptions.RemoveEmptyEntries));
        return Path.Combine(Root, head, full[drive.Length..].TrimStart('\\', '/'));
    }

    /// <summary>一个文件的备份放在哪。</summary>
    public static string Of(string live)
    {
        var full = Path.GetFullPath(live);
        return Path.Combine(DirOf(Path.GetDirectoryName(full)!), Path.GetFileName(full) + ".bak");
    }

    /// <summary>把旧内容写成 <paramref name="live"/> 的备份：先写 .tmp 再顶上，写一半断电不会留下半截备份。
    /// 写不进去就抛、并点名是备份那一头——宁可这次不存，也不能悄悄丢掉上一版。</summary>
    public static void Put(string live, byte[] bytes)
    {
        var bak = Of(live);
        var temp = bak + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(bak)!);
            File.WriteAllBytes(temp, bytes);
            File.Move(temp, bak, true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new IOException($"备份写不进去 / cannot write the backup: {bak} — {e.Message}", e);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }

    /// <summary>老版本留在文件旁边的 <c>*<paramref name="suffix"/></c> 搬进备份根（SORA 10-26 定：自动搬；备份根里已经有同名的就不动）。
    /// 搬不动的（被占用、没权限）跳过，下次启动再试。</summary>
    public static void Adopt(string dir, string suffix)
    {
        try
        {
            if (!Directory.Exists(dir)) return;
            foreach (var old in Directory.GetFiles(dir, "*" + suffix))
            {
                var bak = Path.Combine(DirOf(dir), Path.GetFileName(old));
                if (File.Exists(bak)) continue;
                try { Directory.CreateDirectory(Path.GetDirectoryName(bak)!); File.Move(old, bak); }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }
}
