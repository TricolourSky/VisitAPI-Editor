namespace VisitAPI.Script;

// 对话页画、改的那份剧本模型（网页收发的 JSON 就是它，字段名照网页那边的小写简写）：节点 = 旁白 + 一句台词 + 选项 + 末尾跳转，
// 译文挂在每句上，注释挂在下一个元素前面。每个元素带着读进来时的那一行原文（Raw）：存盘时意思没变就照抄原文，没改的行一个字都不动。

/// 整份剧本。
public sealed class SDoc
{
    /// 商人 id（文件头 `trader 名字 id`）
    public string? Trader { get; set; }
    /// 商人显示名
    public string? Name { get; set; }
    public string? Start { get; set; }
    /// 文件头 `first 节点`：只在「-> @start」的对话点第一次把人带进来时走这个节点。
    public string? First { get; set; }
    /// 文件头 `when level>=2 standing>=0.2 -> 节点`：按玩家等级 / 这家商人的好感换入口，写在前面的先匹配。
    public List<SWhen> When { get; set; } = [];
    /// 文件头 `tab if 任务=状态/状态`：任务在这些状态时商人页的「访问」才能点（不满足变灰）。Tab = 任务 id，TabS = 状态号。
    public string? Tab { get; set; }
    public List<int> TabS { get; set; } = [];
    /// 文件头 `scene 名字`：作者自制的 3D 场景（`auto` = 按商人 id 找）；`actor`：编译器只解析不用，原样留着。
    public string? Scene { get; set; }
    public string? Actor { get; set; }
    /// 文件头 `addon`：给原版商人入口页加选项的加话剧本。原版商人的剧本没写的，存盘时编辑器补上（ScriptSave.AddAddon）。
    public bool Addon { get; set; }
    /// 文件头（第一个节点之前）一行一条，按文件里的顺序。
    public List<SHead> HeadRaw { get; set; } = [];
    /// 任务别名 → 24 位 id；AliasOrder 是别名在文件头出现的顺序。
    public Dictionary<string, string> Alias { get; set; } = [];
    public List<string> AliasOrder { get; set; } = [];
    public List<STrig> Triggers { get; set; } = [];
    /// 触发点提示语的译文，和 Triggers 按下标对齐（语言 → 文字）。
    public List<Dictionary<string, string>?> TrigTr { get; set; } = [];
    public Dictionary<string, string>? NameTr { get; set; }
    public List<SNode> Nodes { get; set; } = [];
    /// .loc 里对不上任何一句的译文（语言 → 原样的「键 = 文本」），存盘时原样写回那份 .loc 的末尾，不丢。
    public Dictionary<string, List<string>> LocKeep { get; set; } = [];
    /// 每份 .loc 开头的说明注释（语言 → 那几行），存盘照原样写回。
    public Dictionary<string, List<string>> LocHead { get; set; } = [];
    /// 每份 .loc 里「对不上任何一句的译文」那一段的小标题（语言 → 原文那一行）：存盘照原样写回，编辑器换过说法的旧标题也不改。
    public Dictionary<string, string> LocKeepHead { get; set; } = [];
    /// 每份 .loc 里存盘写不回去的行数（语言 → 几行）：.loc 整份重写，手写的注释（含紧贴在译文上面、和现在原文对不上的那行）、
    /// 手写的小标题、空的译文、没有等号的行、重复的键都会去掉。读的时候数出来，问题清单提醒一句；只给人看，存盘不用。
    public Dictionary<string, int> LocDrop { get; set; } = [];
    /// 可能错位的译文（语言 → 那几句）：译文上面那行「# 原文」不是这一句现在的原文，却正好是本剧本里另一句的原文（ScriptFiles.Shifted），
    /// 多半是 .loc 和 .dlg 差了一代。不算进 LocDrop，问题清单单独一类提醒；只给人看，存盘不用。
    public Dictionary<string, List<SShift>> LocShift { get; set; } = [];
    /// 文件最后有没有换行（照原样写回）。
    public bool FinalNewline { get; set; } = true;
    /// 编译器读这份剧本时说的话（错误和警告，带行号）。只给人看。
    public List<string> Warn { get; set; } = [];
    /// 编辑器放不进界面的写法（一节点几句台词之类）。非空 = 这份剧本只能看、不能存，原文件一个字不动。
    public List<string> Locked { get; set; } = [];
    /// 盘上那份是 4.1.6 的旧写法：不硬读，GET /api/dlg 在内存里把它转成 5.0（ScriptConvert）—— 能转时模型是转换后的只读预览（回包另带 convert 报告），
    /// 有 5.0 做不到的写法时模型是空的。存盘一律拒（FileApi.Save 的 unsafe_source）。
    public bool Old { get; set; }
}

/// 一句可能错位的译文（SDoc.LocShift）：Key = .loc 里的键，Was = 它上面那行记的原文，Now = 这一句现在的原文。
public sealed class SShift
{
    public string Key { get; set; } = "";
    public string Was { get; set; } = "";
    public string Now { get; set; } = "";
}

/// 文件头的一行。K：raw（原样照抄 V）/ trader / start / addon / first / tab / scene / actor / quest（I = 第几个别名）/
/// trigger（I = 第几条触发点）/ when（I = 第几条）。
public sealed class SHead
{
    public string K { get; set; } = "raw";
    public int I { get; set; }
    public string? V { get; set; }
    public string? Raw { get; set; }
}

/// `when 条件… -> 节点` 一条（条件全部满足才走）。
public sealed class SWhen
{
    public string Node { get; set; } = "";
    public List<SCond> Conds { get; set; } = [];
}

/// `level>=4` / `standing<=0.2`：F = level / standing，Le = 是不是 `<=`。
public sealed class SCond
{
    public string F { get; set; } = "level";
    public bool Le { get; set; }
    public double V { get; set; }
}

/// 触发点（网页字段 kind / place / node / gate / prompt …），任务一律是 24 位 id（别名已经换掉）；Start = 进图开始章节、Fail = 让任务失败、
/// Done = 还要某个目标打勾、Zone = 区域名，Place 是逗号连起来的几张图。一条线只做一件事：Node / Accept / Finish / Start / Fail 至多一个有值（编译器 `->` 只认一个）。
public sealed class STrig
{
    public string Kind { get; set; } = "";
    public string Place { get; set; } = "";
    public string? X { get; set; }
    public string? Y { get; set; }
    public string? Z { get; set; }
    public string Node { get; set; } = "";
    public string Dist { get; set; } = "";
    public string Enter { get; set; } = "";
    public bool Once { get; set; }
    public bool Auto { get; set; }
    public string Accept { get; set; } = "";
    public string Finish { get; set; } = "";
    public string Start { get; set; } = "";
    public string Fail { get; set; } = "";
    /// `if` 后面那一串：`<任务id>=<状态>[/<状态>]`，没写是空串。
    public string Gate { get; set; } = "";
    public string Done { get; set; } = "";
    public string Prompt { get; set; } = "";
    public string Zone { get; set; } = "";
    public string? Raw { get; set; }
}

public sealed class SNode
{
    public string Name { get; set; } = "";
    /// 节点背景；视频只播一次写成「文件名 once」。
    public string? Bg { get; set; }
    /// 节点头 `bgm 文件`：节点第一句出现时开始放。
    public string? Bgm { get; set; }
    public List<SNarr> Narr { get; set; } = [];
    /// 这个节点的那句台词；空串 = 没写（只有选项的节点编译器会补一句「……」）。
    public string Npc { get; set; } = "";
    /// 台词的语音 `audio 文件`。
    public string? Audio { get; set; }
    /// 台词的原版动作 `anim 名字`、原版语音 `voice 名字`（一句各一个，原版商人的 3D 房间里放）；VoiceSec = `voice 名字 秒数` 的秒数原文（自己录的，没写是 null）。
    public string? Anim { get; set; }
    public string? Voice { get; set; }
    public string? VoiceSec { get; set; }
    /// 台词排在第几条旁白之后（后面的旁白是选完选项才播的尾声）；null = 没写台词。
    public int? NpcAt { get; set; }
    public Dictionary<string, string>? NpcTr { get; set; }
    public string? NpcRaw { get; set; }
    public List<SOpt> Opts { get; set; } = [];
    /// 说完最后一句自动跳到哪个节点（新语法写在最后一句后面：`… -> 节点`）。
    public string? Jump { get; set; }
    /// 挂在节点头 / 台词 / 节点末尾的注释和空行，原样写回。
    public List<string> Lead { get; set; } = [];
    public List<string> NpcLead { get; set; } = [];
    public List<string> JumpLead { get; set; } = [];
    public List<string> Tail { get; set; } = [];
    public string? Raw { get; set; }
}

public sealed class SNarr
{
    public string Text { get; set; } = "";
    public string? Bg { get; set; }
    /// 这句旁白的语音 `audio 文件`。
    public string? Audio { get; set; }
    public List<string>? Lead { get; set; }
    public Dictionary<string, string>? Tr { get; set; }
    public string? Raw { get; set; }
}

/// 玩家选项：两道门（Gate / Gate2，各自 `if` 或 `ifnot`）、`setstatus`、`once`、`always` 都有写法。
/// Standing.Who（好感加给别家商人）没有写法（`standing` 只给本剧本的商人）：见到就拒存。
public sealed class SOpt
{
    public string T { get; set; } = "";
    public string? To { get; set; }
    public SAct? Act { get; set; }
    public List<SAct>? ExtraActs { get; set; }
    public SGate? Gate { get; set; }
    public SGate? Gate2 { get; set; }
    /// `once`：一个档案只能点一次。
    public bool Once { get; set; }
    /// `always`：不补自动门，接 / 交只在合法时执行。
    public bool Always { get; set; }
    public SStanding? Standing { get; set; }
    /// `setstatus 任务=状态`：只认 Started / Success / Fail（2 / 4 / 5）。
    public SSetSt? Setst { get; set; }
    public SItems? Ifitems { get; set; }
    public SVar? Setvar { get; set; }
    public SVar? Ifvar { get; set; }
    /// `done 目标id`：这个目标打勾了才出现。页面上一条；写了几条的整份只能看。任务由任务库里谁有这个目标定，不存在这里。
    public string? Done { get; set; }
    public SConfirm? Confirm { get; set; }
    public List<string>? Lead { get; set; }
    public Dictionary<string, string>? Tr { get; set; }
    public string? Raw { get; set; }
}

/// accept / complete / handover 一个任务（一条选项每种只能一个）。
public sealed class SAct { public string Kind { get; set; } = ""; public string Q { get; set; } = ""; }
/// `if 任务=状态/状态`（Kind = if）或 `ifnot …`（任务不在这些状态才出现）：S 是状态号（0 Locked … 5 Fail，编译器另认 6～10）。
public sealed class SGate { public string Kind { get; set; } = "if"; public string Q { get; set; } = ""; public List<int> S { get; set; } = []; }
/// `setstatus 任务=状态`：V 是状态号。
public sealed class SSetSt { public string Q { get; set; } = ""; public int V { get; set; } }
public sealed class SStanding { public string? Who { get; set; } public double D { get; set; } }
/// `ifitems [任务]`：Q 空 = 用这条选项 handover 的那个任务。
public sealed class SItems { public string Q { get; set; } = ""; }
public sealed class SVar { public string N { get; set; } = ""; public int V { get; set; } }
public sealed class SConfirm { public string? Key { get; set; } public string? No { get; set; } }
