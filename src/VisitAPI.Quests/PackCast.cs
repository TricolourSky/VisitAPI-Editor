using System.Text.Json;
using static VisitAPI.Quests.ReadOnlyJson;   // Str：取字段，全项目共用那一份（见 ReadOnlyJson）

namespace VisitAPI.Quests;

/// 内容包 hideout\*.json（藏身处角色，作者手写、编辑器不改它）：对话页只要知道「对着角色按 F 从哪些节点开口」，这些节点算入口、不标成没接上。只读。
public static class PackCast
{
    /// 这份剧本（文件名）里藏身处角色开口的节点名，照文件里的写法、不重复。判法同服务端 HideoutRouter：剧本 = script，没写就是 trader 那份；
    /// 没写 node 的从对话入口开，不算。文件读不动、写坏了、不是数组的跳过（开服时服务端自己报）
    public static List<string> Nodes(string pack, string script)
    {
        var nodes = new List<string>();
        var dir = Path.Combine(pack, "hideout");
        if (script.Length == 0 || !Directory.Exists(dir)) return nodes;
        foreach (var file in Directory.GetFiles(dir, "*.json").Order(StringComparer.OrdinalIgnoreCase))
        {
            try
            {
                using var doc = JsonDocument.Parse(JsonBytes.Read(file), new() { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
                if (doc.RootElement.ValueKind != JsonValueKind.Array) continue;
                foreach (var one in doc.RootElement.EnumerateArray())
                {
                    var owner = Str(one, "script") is { Length: > 0 } named ? named : Str(one, "trader");
                    var node = Str(one, "node");
                    if (node.Length > 0 && owner.Equals(script, StringComparison.OrdinalIgnoreCase) && !nodes.Contains(node)) nodes.Add(node);
                }
            }
            catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException) { }
        }
        return nodes;
    }
}
