namespace VisitAPI.Quests;

/// 一批要落盘的文件：先准备整批新内容与恢复副本，任一替换失败时恢复已写入的文件和原有备份（备份住在 Backups）。
public sealed class FileBatch
{
    /// Rotate = 整捆轮换的一员（见 Member：这一代备份 = 存盘前的它，没变也留、存盘前不在就清掉旧 .bak）；
    /// Live = 现役文件要不要换（内容变了才换，整捆里没变的成员只换备份）；NoBak = 只写现役、备份一点不碰（见 BytesNoBackup）。
    sealed record Change(string Path, byte[]? Before, byte[]? After, byte[]? Backup, bool Rotate, bool Live, bool NoBak);
    sealed record Staged(Change Change, string Pending, string Original, string Backup);
    readonly List<Change> _changes = [];

    static byte[]? Read(string path) => File.Exists(path) ? File.ReadAllBytes(path) : null;
    static bool Equal(byte[]? a, byte[]? b) => a == null ? b == null : b != null && a.AsSpan().SequenceEqual(b);

    public void Json(string path, System.Text.Json.Nodes.JsonNode node, JsonFile.Style? style)
    {
        var before = Read(path);
        Add(path, before, JsonFile.Bytes(node, style, before));
    }

    public void Bytes(string path, byte[] after) => Add(path, Read(path), after);

    public void Delete(string path) => Add(path, Read(path), null);

    /// 写这一份、它的备份一点不碰（不留这一代、也不清旧的），内容没变就不写（同 Bytes）。
    /// ⚠️ 新建剧本时 .dlg 和各 .loc 都走这里：盘上的 .dlg 是空文件，不值得留一代，更不能顶掉备份根里旧剧本那一捆（换掉或添一份 .loc.bak 都会混代）。
    public void BytesNoBackup(string path, byte[] after)
    {
        var before = Read(path);
        if (!Equal(before, after)) Push(path, before, after, rotate: false, noBak: true);
    }

    /// 一捆文件（.dlg 和它的各 .loc，见 TextFile.WriteScript）里的一员，内容没变也照样留备份：这一代备份 = 存盘前那一刻的它
    /// （after 和盘上一样或 null = 这次不写它，也留）；存盘前不在的（新加的语言）清掉上上代的旧 .bak，免得混代。整捆没变由调用方先判、别调。
    public void Member(string path, byte[]? after)
    {
        var before = Read(path);
        after ??= before;
        if (before == null && after == null && !File.Exists(Backups.Of(path))) return;   // 哪边都没有：不是这一捆的
        Push(path, before, after, rotate: true);
    }

    /// 整捆里要挪走的一员（4.1.6 剧本转换 / 导入时整捆换成新剧本、新剧本没有的语言）：这一代备份 = 存盘前的它，现役删掉
    /// （留着的话对不上的旧译文会按键挂到新剧本的句子上）；存盘前就不在的同 Member（清掉上上代的旧 .bak）。
    public void MemberGone(string path)
    {
        var before = Read(path);
        if (before == null && !File.Exists(Backups.Of(path))) return;   // 哪边都没有：不是这一捆的
        Push(path, before, null, rotate: true);
    }

    void Add(string path, byte[]? before, byte[]? after)
    {
        if (Equal(before, after)) return;
        Push(path, before, after, rotate: false);
    }

    void Push(string path, byte[]? before, byte[]? after, bool rotate, bool noBak = false)
    {
        path = Path.GetFullPath(path);
        if (_changes.Any(c => c.Path.Equals(path, StringComparison.OrdinalIgnoreCase)))
            throw new IOException($"Duplicate save target: {path}");
        if (Directory.Exists(path) || Directory.Exists(Backups.Of(path)))
            throw new IOException($"Save target is a directory: {path}");
        _changes.Add(new(path, before, after, Read(Backups.Of(path)), rotate, !Equal(before, after), noBak));
    }

    static void Prepare(Staged s)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(s.Change.Path)!);
        if (s.Change.Live && s.Change.After != null) File.WriteAllBytes(s.Pending, s.Change.After);
        if (s.Change.Live && s.Change.Before != null) File.WriteAllBytes(s.Original, s.Change.Before);
        if (s.Change.Backup != null) File.WriteAllBytes(s.Backup, s.Change.Backup);
    }

    /// 先把旧内容写进备份、再换现役，换失败就把上一代备份放回去再报错。整捆成员：存盘前不在的清掉旧 .bak，内容没变的只换备份、现役不动；NoBak 的只换现役。
    static void Apply(Staged s)
    {
        var c = s.Change;
        if (!Equal(Read(c.Path), c.Before) || !Equal(Read(Backups.Of(c.Path)), c.Backup))
            throw new IOException($"File changed while preparing save: {c.Path}");
        if (!c.NoBak)
        {
            if (c.Before != null) Backups.Put(c.Path, c.Before);
            else if (c.Rotate && c.Backup != null) File.Delete(Backups.Of(c.Path));
        }
        if (!c.Live) return;
        try
        {
            if (c.After == null) File.Delete(c.Path);
            else if (c.Before == null) File.Move(s.Pending, c.Path);
            else File.Replace(s.Pending, c.Path, null, true);
        }
        catch
        {
            // 现役没动；上一代备份放不回去也只是少一代备份，别让它盖掉真正的错误
            if (!c.NoBak && (c.Before != null || c.Rotate)) try { PutBack(s); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
            throw;
        }
    }

    static void PutBack(Staged s)
    {
        var bak = Backups.Of(s.Change.Path);
        if (s.Change.Backup != null) File.Move(s.Backup, bak, true);
        else if (File.Exists(bak)) File.Delete(bak);
    }

    static void Restore(Staged s)
    {
        var c = s.Change;
        if (c.Live)
        {
            if (!Equal(Read(c.Path), c.After)) throw new IOException($"File changed during rollback: {c.Path}");
            if (c.Before == null) File.Delete(c.Path);
            else File.Move(s.Original, c.Path, true);
        }
        if (!c.NoBak) PutBack(s);
    }

    public bool Commit()
    {
        if (_changes.Count == 0) return false;
        var key = ".visitapi-" + Guid.NewGuid().ToString("N");
        var staged = _changes.Select(c => new Staged(c, c.Path + key + ".pending", c.Path + key + ".original", Backups.Of(c.Path) + key)).ToArray();
        var applied = new List<Staged>();
        var cleanup = true;
        try
        {
            foreach (var s in staged) Prepare(s);
            foreach (var s in staged) { Apply(s); applied.Add(s); }
            return true;
        }
        catch (Exception failure)
        {
            var errors = new List<Exception> { failure };
            foreach (var s in applied.AsEnumerable().Reverse())
                try { Restore(s); } catch (Exception e) { cleanup = false; errors.Add(e); }
            if (!cleanup) throw new IOException("Save recovery incomplete. Original copies remain beside the affected files and their backups: " + key, new AggregateException(errors));
            throw;
        }
        finally
        {
            if (cleanup) foreach (var s in staged)
                foreach (var path in new[] { s.Pending, s.Original, s.Backup })
                    try { File.Delete(path); } catch (IOException) { }
        }
    }
}
