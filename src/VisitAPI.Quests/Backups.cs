using VisitAPI.Script;

namespace VisitAPI.Quests;

/// 覆盖 / 删除前留的那一份备份放在哪：编辑器数据文件夹的 backups\（启动时设 Root），按原文件完整路径分层、盘符当第一层
/// （D:\SPT\…\quests\a.json → backups\D\SPT\…\quests\a.json.bak，两个模组同名的 assort.json 不撞）；每个文件只留上一版，还原 = 和现役对调（见 BackupApi）。
/// ⚠️ 别借 File.Replace 的第三个参数留备份：备份和原文件不在同一个盘时它会把备份删掉；一律先 Put 写好备份再替换原文件（见 FileBatch）。
public static class Backups
{
    /// 备份根：编辑器启动时设成数据文件夹的 backups\（测试用环境变量 VISITAPI_EDITOR_BACKUPS 关进 FakeEFT，见 Program.CheckBackupRoot）；
    /// 默认值（exe 旁）只给直接用这个库的 rt.exe / CompatibilityProbe。
    public static string Root { get; set; } = Path.Combine(AppContext.BaseDirectory, "visitapi-editor-backups");

    /// 某个目录在备份根下对应的目录：D:\ → D，\\server\share → server_share。
    public static string DirOf(string dir) => Path.Combine(Root, Layer(dir));

    /// 一个目录按完整路径分层成相对路径：盘符一层 + 路径照抄、去掉末尾的 \（D:\SPT5.0 → D\SPT5.0，\\server\share\x → server_share\x）；编辑器的数据文件夹也按它分。
    public static string Layer(string dir)
    {
        var full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(dir));
        var drive = Path.GetPathRoot(full) ?? "";
        var head = string.Join("_", drive.Split(['\\', '/', ':'], StringSplitOptions.RemoveEmptyEntries));
        return Path.Combine(head, full[drive.Length..].TrimStart('\\', '/'));
    }

    /// 一个文件的备份放在哪。
    public static string Of(string live)
    {
        var full = Path.GetFullPath(live);
        return Path.Combine(DirOf(Path.GetDirectoryName(full)!), Path.GetFileName(full) + ".bak");
    }

    /// 一份剧本这一捆的成员（.dlg 和它的各 .loc 一起备份、一起还原），回现役路径：.dlg、现役有的 .loc、现役没了但还有 .loc.bak 的语言。
    /// 认 .loc 的规矩同 ScriptFiles.LocLang；存盘轮换（TextFile.WriteScript）和还原页（BackupApi）都按这一捆算。
    public static List<string> ScriptMembers(string dlgPath)
    {
        var full = Path.GetFullPath(dlgPath);
        var stem = Path.GetFileNameWithoutExtension(full);
        var members = ScriptFiles.Bundle(full);
        var bakDir = DirOf(Path.GetDirectoryName(full)!);
        if (!Directory.Exists(bakDir)) return members;
        foreach (var bak in Directory.GetFiles(bakDir, stem + ".*.loc.bak").OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
        {
            var name = Path.GetFileName(bak)[..^4];   // 去掉 .bak
            var live = Path.Combine(Path.GetDirectoryName(full)!, name);
            if (ScriptFiles.LocLang(name, stem) != null && !members.Contains(live, StringComparer.OrdinalIgnoreCase)) members.Add(live);
        }
        return members;
    }

    /// 把旧内容写成 live 的备份：先写 .tmp 再顶上（断电不留半截）；写不进去就抛、点名是备份那一头（宁可这次不存，也不悄悄丢掉上一版）。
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

    /// 文件旁边留着的 *suffix（旧版编辑器放在模组文件夹里的备份）搬进备份根；备份根里已有同名的不动，搬不动的（占用、没权限）跳过、下次启动再试。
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
