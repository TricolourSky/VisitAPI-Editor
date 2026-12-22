namespace VisitAPI.Quests;

/// 读 json 文件的字节，顺手去掉 UTF-8 BOM。
/// ⚠️ JsonDocument.Parse(byte[]) 不认 BOM（见到 EF BB BF 直接抛），记事本、PowerShell 却默认写 BOM：不去的话那个 mod 的商人会从列表里静默消失、只剩「未知商人」。
public static class JsonBytes
{
    public static byte[] Read(string path)
    {
        var b = File.ReadAllBytes(path);
        return HasBom(b) ? b[3..] : b;
    }

    /// 前三个字节是不是 UTF-8 BOM（EF BB BF）；读 json、看文件原样式、照原样写回都用这一处。
    public static bool HasBom(byte[] b) => b.Length >= 3 && b[0] == 0xEF && b[1] == 0xBB && b[2] == 0xBF;
}
