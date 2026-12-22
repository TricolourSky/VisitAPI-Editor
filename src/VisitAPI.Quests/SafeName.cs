namespace VisitAPI.Quests;

/// 单段文件名牢笼，所有「外面传进来的名字 + 服务端自己拼目录」的接口共用这一处。
/// ⚠️ 只查分隔符和 .. 不够：C:x.json 不含分隔符但 IsPathRooted 为真（Path.Combine 会原样返回它、落到进程当前目录）；a.json:stream 是 NTFS 数据流；
/// 末尾的点和空格会被 Win32 悄悄剥掉（x.json. 和 x.json 是同一个文件）。
public static class SafeName
{
    public static bool Ok(string? n) =>
        !string.IsNullOrEmpty(n)
        && n == Path.GetFileName(n)          // 不带目录（GetFileName 也把 ':' 当分隔符，C:x.json 到不了这一步）
        && !Path.IsPathRooted(n)
        && !n.Contains(':') && !n.Contains("..")
        && n.Trim() == n && !n.EndsWith('.')
        && !n.Any(char.IsControl);
}
