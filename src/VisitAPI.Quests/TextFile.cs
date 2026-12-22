using System.Text;
using VisitAPI.Script;

namespace VisitAPI.Quests;

/// 文本文件（剧本、.loc、zones 等）照原样落盘：BOM / 换行照原文件，经 FileBatch 一起成功或一起退回。
public static class TextFile
{
    /// 照原文件的 BOM / 换行写回，内容没变就不写；落盘走 FileBatch（先写临时文件、备份进 Backups、失败回滚）。
    public static bool Write(string path, string text)
    {
        var batch = new FileBatch();
        batch.Bytes(path, Bytes(path, text));
        return batch.Commit();
    }

    /// 剧本连同译文一起落盘：.dlg 和它的各 .loc 当一捆，进同一个 FileBatch（一起成功或一起退回），每份照它自己现在的 BOM / 换行。
    /// 一捆里有一份变了就整捆轮换备份（这一代 = 存盘前那一刻的整捆，见 Rotate；成员见 Backups.ScriptMembers）；新建剧本例外，见方法里的 ⚠️。
    /// 任务页挂接（DlgLinks.Apply）和对话页存盘（FileApi）都走这里，.loc 的写法只改这一处；回 false = 和盘上一样、什么都没动。
    public static bool WriteScript(string dlgPath, ScriptSave.Built built)
    {
        var dlg = Path.GetFullPath(dlgPath);
        var writes = new Dictionary<string, byte[]?>(StringComparer.OrdinalIgnoreCase) { [dlg] = Bytes(dlg, built.Dlg) };
        foreach (var (lang, text) in built.Locs)
        {
            var p = Path.GetFullPath(ScriptFiles.LocPath(dlgPath, lang));
            writes[p] = Bytes(p, text);
        }
        var batch = new FileBatch();
        // ⚠️ 新建剧本（.dlg 存盘前不在或是空文件）整捆走 BytesNoBackup：只写现役、备份一点不碰。.dlg 不在只会是在编辑器外被删了（或外面先建了个空 X.dlg），
        // 备份根里那一捆是旧剧本最后的痕迹：按整捆换代会把它清掉，留一份 .loc.bak 又会混代（旧剧本配新译文，还原后每句挂上一句的译文）。
        // 现役的旧译文不会丢（对不上任何一句，停在新 .loc 末尾「对不上的译文」那段）；新剧本第二次存（.dlg 有字了）才按整捆换代。
        if (!File.Exists(dlg) || Blank(dlg))
        {
            foreach (var (p, bytes) in writes) batch.BytesNoBackup(p, bytes!);
            return batch.Commit();
        }
        return Rotate(dlg, writes, batch);
    }

    /// 整捆换代（.dlg 存盘前在、有字）：一捆里有一份变了就整捆一起轮换备份，没变就什么都不动、回 false。
    /// writes：路径 → 新内容；值是 null = 这一份从现役挪走（这一代备份留它：转换时新剧本没有的语言，见 ReplaceScript）。
    static bool Rotate(string dlg, Dictionary<string, byte[]?> writes, FileBatch batch)
    {
        if (writes.All(w => Same(w.Key, w.Value))) return false;
        foreach (var m in Backups.ScriptMembers(dlg).Union(writes.Keys, StringComparer.OrdinalIgnoreCase))
        {
            if (writes.TryGetValue(m, out var after) && after == null) batch.MemberGone(m);
            else batch.Member(m, after);
        }
        return batch.Commit();
    }

    /// 盘上那份已经是这个样子（null = 本来就不在）。
    static bool Same(string path, byte[]? bytes) =>
        bytes == null ? !File.Exists(path) : File.Exists(path) && File.ReadAllBytes(path).AsSpan().SequenceEqual(bytes);

    /// 4.1.6 剧本转换 / 导入：整捆换成转换器写出的新剧本（照转换器原样 UTF-8 无 BOM、\n 换行，和 dlgconvert 一字不差）；新剧本没有的语言把现役 .loc 挪进备份
    /// （留着的话对不上的旧译文会按键挂到新剧本的句子上），返回挪走的那几份。.dlg 在且有字 → 整捆换代（Rotate）；不在或是空文件 → 新建（.dlg 不留备份，
    /// 残留的同名 .loc 被盖掉或挪走时照单个文件留一份备份）。keepAs = 被换掉的 4.1.6 原件另存到这里（备份只留一代、转换会丢东西，原件是唯一完整的记录；同一批落盘、不参与轮换；null 或没有原件时不存）。
    public static List<string> ReplaceScript(string dlgPath, string dlgText, IEnumerable<(string Lang, string Text)> locs, string? keepAs = null)
    {
        var dlg = Path.GetFullPath(dlgPath);
        var writes = new Dictionary<string, byte[]?>(StringComparer.OrdinalIgnoreCase) { [dlg] = Utf8.GetBytes(dlgText) };
        foreach (var (lang, text) in locs) writes[Path.GetFullPath(ScriptFiles.LocPath(dlg, lang))] = Utf8.GetBytes(text);
        var gone = ScriptFiles.Locs(dlg).Select(x => Path.GetFullPath(x.Path)).Where(p => !writes.ContainsKey(p)).ToList();
        foreach (var p in gone) writes[p] = null;
        var batch = new FileBatch();
        if (File.Exists(dlg) && !Blank(dlg))
        {
            if (keepAs != null) batch.BytesNoBackup(keepAs, File.ReadAllBytes(dlg));
            Rotate(dlg, writes, batch);
            return gone;
        }
        foreach (var (p, bytes) in writes)
        {
            if (bytes == null) batch.Delete(p);                                   // 残留的旧译文：挪进它自己的备份
            else if (p.Equals(dlg, StringComparison.OrdinalIgnoreCase)) batch.BytesNoBackup(p, bytes);
            else batch.Bytes(p, bytes);                                           // 现役没有 = 不碰备份；有（残留的）= 留它一份
        }
        batch.Commit();
        return gone;
    }

    /// 转换器落盘的编码（dlgconvert 用 UTF8Encoding(false)，不写 BOM）。
    static readonly Encoding Utf8 = new UTF8Encoding(false);

    /// 空文件：去掉开头的 BOM 和所有空白后一个字都没有（0 字节、只有 BOM 和换行都算；有任何字，哪怕一行注释都不算）。
    /// 导入预览也拿它说「工作区里那份是空文件」（ConvertApi：空文件走新建、没有整捆的票，网页不能说「还原页能换回」）。
    public static bool Blank(string path) => Encoding.UTF8.GetString(File.ReadAllBytes(path)).TrimStart((char)0xFEFF).Trim().Length == 0;

    /// 要写进 path 的字节：照那个文件现在的 BOM 和换行（新文件：没有 BOM、\n）；几个文件一起存时交给同一个 FileBatch。
    public static byte[] Bytes(string path, string text)
    {
        var old = File.Exists(path) ? File.ReadAllBytes(path) : null;
        var bom = old != null && JsonBytes.HasBom(old);
        // ⚠️ 比之前去掉 BOM：GetString 不去，原文第一行多一个 U+FEFF，和新文本第一行永远对不上
        if (old != null) text = Newlines(Encoding.UTF8.GetString(old).TrimStart((char)0xFEFF), text.Replace("\r\n", "\n"));
        var bytes = Encoding.UTF8.GetBytes(text);
        return bom ? [239, 187, 191, .. bytes] : bytes;
    }

    /// 换行照原文件：整份一种换行的照那一种；两种混着的（在不同编辑器里改过），没改的行照它原来的换行、新行用多的那种（不然什么都没改存一次也每行都变）。
    public static string Newlines(string previous, string text)
    {
        var old = previous.Split('\n');
        var ends = old.Take(old.Length - 1).Select(l => l.EndsWith('\r')).ToList();   // 第 i 行后面的换行是不是 \r\n（最后一段后面没有换行）
        var crlf = ends.Count(e => e);
        if (crlf == 0) return text;
        if (crlf == ends.Count) return text.Replace("\n", "\r\n");
        var lines = text.Split('\n');
        var match = Align(old.Select(l => l.TrimEnd('\r')).ToArray(), lines);
        var sb = new StringBuilder(text.Length + lines.Length);
        for (var i = 0; i < lines.Length; i++)
        {
            sb.Append(lines[i]);
            if (i == lines.Length - 1) break;
            var k = match[i];
            sb.Append((k >= 0 && k < ends.Count ? ends[k] : crlf * 2 > ends.Count) ? "\r\n" : "\n");
        }
        return sb.ToString();
    }

    /// 新文本每一行对上原文件的哪一行（最长公共子序列：没改的行先后不变），对不上 = -1。先把开头、结尾相同的行直接对上，只对中间改过的那一段；
    /// 中间那段还是太大（几千行 × 几千行）就不对，那一段按多的那种换行。
    static int[] Align(string[] a, string[] b)
    {
        var match = Enumerable.Repeat(-1, b.Length).ToArray();
        var head = 0;
        while (head < a.Length && head < b.Length && a[head] == b[head]) { match[head] = head; head++; }
        var tail = 0;
        while (tail < a.Length - head && tail < b.Length - head && a[^(tail + 1)] == b[^(tail + 1)]) { match[b.Length - 1 - tail] = a.Length - 1 - tail; tail++; }
        int n = a.Length - head - tail, m = b.Length - head - tail;
        if ((long)n * m > 20_000_000) return match;
        var dp = new int[n + 1, m + 1];
        for (var i = n - 1; i >= 0; i--)
            for (var j = m - 1; j >= 0; j--)
                dp[i, j] = a[head + i] == b[head + j] ? dp[i + 1, j + 1] + 1 : Math.Max(dp[i + 1, j], dp[i, j + 1]);
        for (int i = 0, j = 0; i < n && j < m;)
        {
            if (a[head + i] == b[head + j]) { match[head + j] = head + i; i++; j++; }
            else if (dp[i + 1, j] >= dp[i, j + 1]) i++;
            else j++;
        }
        return match;
    }
}
