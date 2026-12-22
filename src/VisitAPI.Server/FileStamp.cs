using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using VisitAPI.Quests;

namespace VisitAPI.Server;

/// 乐观锁的指纹：绑在根的绝对路径上（Root）+ 实际读到的每个文件的字节（Files = 根哈希:文件哈希）。
static class FileStamp
{
    public static string Root(string root) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
        Path.TrimEndingDirectorySeparator(Path.GetFullPath(root)).ToUpperInvariant())));

    public static string Files(string root, IEnumerable<string> files)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (var file in files.OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
        {
            hash.AppendData(Encoding.UTF8.GetBytes(Path.GetRelativePath(root, file) + "\0"));
            hash.AppendData(SHA256.HashData(File.ReadAllBytes(file)));
        }
        return Root(root) + ":" + Convert.ToHexString(hash.GetHashAndReset());
    }

    public static bool SameRoot(string? stamp, string root) => stamp != null && stamp.StartsWith(Root(root) + ":", StringComparison.Ordinal);
}

/// 三个存 json 的接口（任务 QuestApi.Save、货架 AssortApi.Save、BOT 服装 BotApi.Save）共用的几步：乐观锁的两道 409、只差大小写的撞名、
/// 拿页面打开时那份（基线）合并、提交失败说原因。返回 null = 这一步过了。
static class SaveSteps
{
    /// 两道 409：带来的快照不是这个根的（换过工作区 / 库）→ workspace_changed；没带快照、或者盘上这批文件在页面打开后被改过（又没确认覆盖）→ stale。
    /// 盘上的指纹（stampNow，要把这批文件读一遍）第一道过了才算；算出来的就是这次存盘认的那份（accepted），提交前还要再比一次。
    public static IResult? StaleCheck(string? sent, bool force, string root, Func<string> stampNow, out string accepted)
    {
        accepted = "";
        if (sent != null && !FileStamp.SameRoot(sent, root))
            return Results.Json(new { error = "workspace_changed" }, statusCode: 409);
        accepted = stampNow();
        if (sent == null || (!force && sent != accepted))
            return Results.Json(new { error = "stale" }, statusCode: 409);
        return null;
    }

    /// 只差大小写的名字（bosskilla.json 对盘上的 BossKilla.json）：表和 NTFS 都当同一份，收下就是拿新内容覆盖人家那份
    /// （空内容还会把它删掉）。前端已拦，这里是第二道。onDisk 盘上的文件名，sent 这次送来的。
    public static IResult? CaseClash(string name, IEnumerable<string> onDisk, IEnumerable<string> sent)
    {
        var clash = onDisk.Concat(sent).FirstOrDefault(k => k != name && k.Equals(name, StringComparison.OrdinalIgnoreCase));
        return clash == null ? null : Results.BadRequest(new { error = "bad_name", name, existing = clash });
    }

    /// 这次要写进 name 的内容：页面带了打开时那份（基线）、盘上也有这个文件，就三方合并（JsonPreserve.Merge：页面改过的照改，
    /// 页面没碰的照盘上的 —— 浏览器读大整数会丢精度，没改的值不能拿页面那份去盖）；否则照收页面送来的。
    /// 合并完先试解析一遍（重复的键这类写出去就读不回来的，现在就抛，不落盘）。
    public static JsonObject MergeBase(string name, JsonObject content, Dictionary<string, JsonObject>? baseFiles, Dictionary<string, JsonObject> onDisk)
    {
        var value = baseFiles?.TryGetValue(name, out var baseline) == true && onDisk.TryGetValue(name, out var original)
            ? (JsonObject)JsonPreserve.Merge(original, baseline, content)! : content;
        JsonPreserve.Parse(value.ToJsonString());
        return value;
    }

    /// 落盘。备份根写不进去（数据文件夹没权限 / VISITAPI_EDITOR_BACKUPS 指错）或现役文件被占时 Commit 抛：原因要说出来（write_fail + why），
    /// 不能只剩一个无正文 500；栈记进数据文件夹里的 visitapi-editor.log（窗口模式没有控制台）。tag 是日志里的前缀。
    public static IResult? Commit(FileBatch batch, string tag)
    {
        try { batch.Commit(); return null; }
        catch (Exception e)
        {
            Program.Log($"[{tag}] 保存失败 / save failed: {e}");
            return Results.Json(new { error = "write_fail", why = e.Message }, statusCode: 500);
        }
    }
}
