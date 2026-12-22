namespace VisitAPI.Server;

/// 允许当背景 / 声音的素材类型。
/// ⚠️ 白名单而不是黑名单：这个接口会把内容包里的文件原样吐给浏览器，放开成"什么都能读"就等于多开了一个读文件的口子。
public static class Media
{
    public static bool IsVideo(string name) =>
        name.EndsWith(".mp4", StringComparison.OrdinalIgnoreCase) ||
        name.EndsWith(".webm", StringComparison.OrdinalIgnoreCase);

    /// 素材清单里算声音的后缀：.wav / .ogg / .mp3（同服务端 Server\PackAssets.cs 登记的 Sounds）。
    /// ⚠️ 游戏插件只放得了 WAV（PCM 8/16/24/32 位或 32 位浮点，Client\PackAudio.cs）：.ogg / .mp3 列出来能选，游戏里不出声，编译器和服务端都会警告。
    public static bool IsAudio(string name) => Path.GetExtension(name).ToLowerInvariant()
        is ".ogg" or ".mp3" or ".wav";

    public static bool IsMedia(string name) => Mime(name) != null;

    public static string? Mime(string name) => Path.GetExtension(name).ToLowerInvariant() switch
    {
        ".png" => "image/png",
        ".jpg" or ".jpeg" => "image/jpeg",
        ".webp" => "image/webp",
        ".gif" => "image/gif",
        ".bmp" => "image/bmp",
        ".mp4" => "video/mp4",
        ".webm" => "video/webm",
        ".ogg" => "audio/ogg",
        ".mp3" => "audio/mpeg",
        ".wav" => "audio/wav",
        _ => null,
    };
}
