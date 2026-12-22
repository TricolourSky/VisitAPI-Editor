using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace VisitAPI.Quests;

/// 四个存储器（任务 / 文案 / 货架 / BOT 外观）共用的写盘样式：读入时记下换行、缩进（几个空格或 Tab）、有没有 BOM，写回照原样
/// （不然作者一个字没改的文件也整份 diff），改过的值只替换那一段（JsonPreserve.Rewrite）。内容没变不写、先写临时文件再顶上由 FileBatch 管。
public static class JsonFile
{
    /// 一份文件的样式；Default（本机换行、2 空格、无 BOM）给新文件和读不到样式的文件用。
    public sealed record Style(bool Bom, string NewLine, int Indent, char IndentChar)
    {
        public static readonly Style Default = new(false, Environment.NewLine, 2, ' ');
    }

    /// 读一眼文件的样式（读不到用默认）；缩进看第一行以空白开头的行。
    public static Style Sniff(string path)
    {
        try
        {
            var bytes = File.ReadAllBytes(path);
            var bom = JsonBytes.HasBom(bytes);
            var text = Encoding.UTF8.GetString(bytes, bom ? 3 : 0, bytes.Length - (bom ? 3 : 0));
            var nl = text.Contains("\r\n") ? "\r\n" : "\n";
            foreach (var line in text.Split('\n'))
            {
                var n = 0; while (n < line.Length && (line[n] == ' ' || line[n] == '\t')) n++;
                if (n > 0 && n < line.Length) return new Style(bom, nl, n, line[0]);
            }
            return new Style(bom, nl, 2, ' ');
        }
        catch { return Style.Default; }
    }

    static readonly Encoding Utf8NoBom = new UTF8Encoding(false), Utf8Bom = new UTF8Encoding(true);

    /// 按样式序列化；中文不转 \uXXXX（作者要用记事本看）。
    public static string Render(JsonNode node, Style? style)
    {
        var s = style ?? Style.Default;
        var opt = new JsonSerializerOptions
        {
            WriteIndented = true, IndentSize = Math.Clamp(s.Indent, 1, 8), IndentCharacter = s.IndentChar == '\t' ? '\t' : ' ',
            NewLine = s.NewLine, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        };
        return node.ToJsonString(opt);
    }

    internal static byte[] Bytes(JsonNode node, Style? style, byte[]? original)
    {
        var s = style ?? Style.Default;
        var text = original == null ? null : Encoding.UTF8.GetString(original).TrimStart('\uFEFF');
        var rendered = text == null ? Render(node, s) : JsonPreserve.Rewrite(text, node, s);
        var body = Utf8NoBom.GetBytes(rendered);
        return s.Bom ? Utf8Bom.GetPreamble().Concat(body).ToArray() : body;
    }
}
