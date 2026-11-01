using System.Text;

namespace VisitAPI.Quests;

public static class TextFile
{
    /// <summary>照原文件的 BOM / 换行写回；内容没变就不写。落盘走 FileBatch：先写 .tmp、备份进 <see cref="Backups"/>、失败回滚。</summary>
    public static bool Write(string path, string text)
    {
        var old = File.Exists(path) ? File.ReadAllBytes(path) : null;
        var bom = old is { Length: >= 3 } && old[0] == 239 && old[1] == 187 && old[2] == 191;
        if (old != null)
        {
            var previous = Encoding.UTF8.GetString(old);
            var newline = previous.Contains("\r\n") ? "\r\n" : "\n";
            text = text.Replace("\r\n", "\n").Replace("\n", newline);
        }
        var bytes = Encoding.UTF8.GetBytes(text);
        if (bom) bytes = new byte[] { 239, 187, 191 }.Concat(bytes).ToArray();
        var batch = new FileBatch();
        batch.Bytes(path, bytes);
        return batch.Commit();
    }
}
