#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace VisitAPI.Packs;

/// <summary>
/// 内容包（一个包 = 一个文件夹）：`SPT_Runtime\user\mods\VisitAPI-Server\packs\&lt;包名&gt;\`，
/// 数据目录（quests\ locales\ items\ zones\ images\ …）和 pack.json 直接放在包里。商人不在包里：VisitAPI 5.0 不登记商人，由作者自己的商人模组登记。
/// 老布局（DLL 旁边的 db\）1.3.7 起不算包。
/// 这份是 5.0 编辑器自己的（VisitAPI.Script.csproj 把它链进来编，Quests / Server 经引用拿到）：5.0 插件有自己的 ContentPacks.cs，4.1 插件链的是 1.3.7 编辑器那份，都不读这里。
/// </summary>
public sealed class PackInfo
{
    public string Name = "";                 // 文件夹名（唯一标识）
    public string Folder = "";               // 包文件夹
}

public static class PackLayout
{
    public const string PacksDir = "packs", PackJson = "pack.json";

    /// <summary>包里放剧本原文的文件夹：.dlg + 各语言 .loc（编辑器读写，游戏不读）。</summary>
    public const string Scripts = "scripts";
    /// <summary>包里放台词语音 / BGM 的文件夹。</summary>
    public const string Audio = "audio";
    /// <summary>包里放对话背景（图片 + 视频）的文件夹。</summary>
    public static readonly string DialogueImages = Path.Combine("images", "dialogue");
    /// <summary>包里放抉择图（&lt;键&gt;_yes.png / &lt;键&gt;_no.png）的文件夹。</summary>
    public static readonly string ChoiceImages = Path.Combine("images", "choices");

    /// <summary>包内图片格 → 1.1 的路由段（客户端和任务文件里的地址不变）：`images\banners` = 横幅（任务 image 字段，`/files/quest/icon/…`），
    /// `images\icons` = 章节图标（visitapi.icon，`/files/quest/chapters_icon/…`）。别的子目录按名字当路由段；`images\quest\&lt;子目录&gt;` 老名字照认。</summary>
    static readonly Dictionary<string, string> ImageRoutes = new(StringComparer.OrdinalIgnoreCase) { ["banners"] = "icon", ["icons"] = "chapters_icon" };
    public static string RouteOf(string folderName) => ImageRoutes.TryGetValue(folderName, out var r) ? r : folderName;
    /// <summary>反过来：路由段 → 推荐的包内文件夹名（编辑器新建 / 搬家用）。</summary>
    public static string FolderOf(string route) => ImageRoutes.FirstOrDefault(kv => kv.Value.Equals(route, StringComparison.OrdinalIgnoreCase)).Key ?? route;

    /// <summary>找包：packs\* 按名字排序各一个（有没有 pack.json 都算）。空列表 = 没有内容。</summary>
    public static IReadOnlyList<PackInfo> Discover(string modDir)
    {
        var list = new List<PackInfo>();
        var packs = Path.Combine(modDir, PacksDir);
        if (Directory.Exists(packs))
            foreach (var dir in Directory.GetDirectories(packs).OrderBy(d => Path.GetFileName(d), StringComparer.OrdinalIgnoreCase))
                list.Add(Read(dir));
        return list;
    }

    /// <summary>一个包：名字就是文件夹名。编辑器用不上 pack.json 里的版本 / 说明，不去读它。</summary>
    public static PackInfo Read(string dir) => new() { Name = Path.GetFileName(dir), Folder = dir };

    /// <summary>数据子目录（quests / locales / items …）：包内直接一层。</summary>
    public static string DataDir(PackInfo p, string kind) => Path.Combine(p.Folder, kind);

    /// <summary>该子目录下的文件，按名字排序（Directory.GetFiles 的顺序不保证，而「先来的赢」得是确定的）。</summary>
    public static string[] DataFiles(PackInfo p, string kind, string pattern = "*.json")
    {
        var dir = DataDir(p, kind);
        return Directory.Exists(dir) ? Directory.GetFiles(dir, pattern).OrderBy(f => f, StringComparer.OrdinalIgnoreCase).ToArray() : Array.Empty<string>();
    }
}
