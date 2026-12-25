# VisitAPI Editor

> SPT 5.0 的可视化剧情编辑器：对话 · 章节 · 任务 · 提示窗 · BOT 服装 · 商人货架

**中文** · [English](README.md)

![VisitAPI Editor](VisitAPI%20Editor%20Showcase.png)

让**不写代码的人**也能给 SPT 写剧情。它和 [VisitAPI](https://github.com/TricolourSky/VisitAPI) 框架配套：在这里写，保存时直接编进内容包，由 VisitAPI 放进游戏。

> 当前版本 **1.4.1**，配 VisitAPI 1.4.1 和 SPT 5.0.0。
>
> 还在用 SPT 4.1.x，请装 [1.3.7](https://github.com/TricolourSky/VisitAPI-Editor/releases/tag/V1.3.7)。

## 能做什么

| | |
|---|---|
| **对话** | 一边是游戏里的对话画面，一边是整条故事的流程图，边写边看。背景图、视频、语音、音乐、3D 场景都能接，每种语言一页，在原位翻译。 |
| **章节** | 照原版剧情页的样子摆出一章：图标、横幅、主要和可选目标、日记、相关物品，直接在上面改。 |
| **任务** | 标准 SPT 任务文件：目标、奖励、邮件、失败分支、任务链。物品、地图和商人从列表里挑，不用背 24 位 id。 |
| **提示窗** | 进图、走到某处、任务推进时，屏幕右侧弹出的那张小卡。 |
| **BOT 服装** | 换 BOT 的头、身体、手、下装和语音，用原版的，或者你的模组自己做的。 |
| **商人货架** | 改商人卖什么、多少钱、几级能买。容器忘了装东西会提醒你。 |
| **还原备份** | 每次保存前自动留一份旧的，改坏了一键换回来。 |
| **使用说明** | 从第一段对话到做一整章剧情，一张卡讲一件事，都配了例子。 |

- **保存就生效**：保存时把剧本编进选中的内容包，写错了会指出是哪一行。
- **给原版商人加话**：能在 Prapor、Therapist 等 12 位原版商人的入口页加上自己的选项，用他们原版的动作和俄语原声。
- **导入 4.1 的剧本**：在「对话」页点「打开」，选「从 4.1.6 导入…」，就能转成新写法。
- **中英双语**：界面、报错和使用说明都有中文和英文。
- **新手引导**：每个模块第一次打开都会带你走一遍。想再看，在「使用说明」页点「重看新手引导」。

## 安装

1. [VisitAPI](https://github.com/TricolourSky/VisitAPI/releases) 的压缩包里已经带着编辑器，装过就不用再下。只要编辑器的话，从 [Releases](../../releases) 下载。
2. 把 `VisitAPI.Editor.exe` 放在 SPT 根目录，和 `EscapeFromTarkov.exe` 同一层，双击打开。
3. 点顶栏的「内容包」，选一个包，或者选「＋ 新建内容包…」。

需要 [.NET 10 桌面运行时（x64）](https://dotnet.microsoft.com/download/dotnet/10.0)。SPT 不带它，没装的话双击时会弹下载提示。

编辑器开在自己的窗口里，用的是系统自带的 WebView2；没有的话改用浏览器打开。想一直用浏览器，加 `--browser` 参数启动。它只在本机 `127.0.0.1` 上运行，关掉窗口就退出。

## 东西放在哪

| | |
|---|---|
| 剧本、任务、图片、声音 | 都在内容包里：`SPT_Runtime\user\mods\VisitAPI-Server\packs\<包名>\`。每个文件夹放什么，见 [VisitAPI 的介绍页](https://github.com/TricolourSky/VisitAPI/blob/main/README.zh-CN.md) |
| BOT 服装、商人货架 | 你选的那个模组的 `db\` |
| 编辑器的设置、日志、备份 | `%LOCALAPPDATA%\VisitAPI Editor\` |

- 改完要重启 SPT 服务端，再开游戏，才看得到。
- 保存剧本时只改你动过的那几行，注释、空行和排版都留着。译文文件（`.loc`）由编辑器整份重写，别在里面手写注释。
- 任务也能存到别的模组下面，但 SPT 不会自己去读任务文件，得由那个模组来加载。VisitAPI 只读自己 `packs\` 里的内容包。

## 从源码构建

要 [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) 和 [Node.js](https://nodejs.org/) 22.12 以上。

编译剧本的源码在 VisitAPI 仓库里，编辑器直接用那一份。所以两个仓库要并排放，VisitAPI 那个文件夹取名 `VisitAPI 5.0`：

```powershell
git clone https://github.com/TricolourSky/VisitAPI "VisitAPI 5.0"
git clone https://github.com/TricolourSky/VisitAPI-Editor
cd VisitAPI-Editor
.\build.ps1        # 产出 publish\VisitAPI.Editor.exe
```

| `src\` 里 | 是什么 |
|---|---|
| `VisitAPI.Web` | 界面（Svelte），编好以后嵌进 exe |
| `VisitAPI.Server` | 窗口和本机网页服务器，exe 从这里产出 |
| `VisitAPI.Script` | 剧本的读写和编译，用的是 VisitAPI 仓库的 `Compiler\` 和 `tools\DlgConvert\` |
| `VisitAPI.Quests` | 任务、BOT 服装、商人货架和备份的读写与校验 |
| `VisitAPI.Packs` | 什么算一个内容包，包里的文件夹怎么放 |

## 许可

[MIT](LICENSE) · © 2026 TricolourSky

编辑器里带的字体和组件各有自己的许可，见 [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt)。
