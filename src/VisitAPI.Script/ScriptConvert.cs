using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using VisitAPI.Compiler;
using VisitAPI.DlgConvert;

namespace VisitAPI.Script;

/// 「4.1.6 剧本一键转成 5.0」：在内存里转、不落盘，转换器就是 dlgconvert 那一份（csproj 链它的源码），做法照它的 Main：
/// OldDlgParser 读旧写法 → 有 Errors（5.0 做不到的写法）就不转 → NewDlgWriter 写 .dlg 和每种译文一份 .loc（母语 ch 不出 .loc），转出来和 dlgconvert 写的一字不差
/// （\n 换行、无 BOM；落盘见 TextFile.ReplaceScript）。只转剧本（对话 + 译文 + 触发点）：4.1.6 包里的任务 / 章节 / 文案不搬。
public static class ScriptConvert
{
    /// 母语：写在 .dlg 里、不出 .loc 的那种语言（同 dlgconvert 的 --native 默认 ch）。
    const string Native = "ch";

    public sealed class Result
    {
        /// 这份是 4.1.6 的写法（ScriptRead 的认法）。false = 已经是 5.0 的写法，没转。
        public bool Old;
        /// 文件名主干（.dlg 之前那一截）：转出来的 .loc 叫「主干.语言.loc」。
        public string Stem = "";
        /// 转出来的 .dlg 原文（\n 换行）。不能转（有 Errors）时是 null。
        public string? Dlg;
        /// 转出来的每种译文：（语言, .loc 原文），顺序 = 4.1.6 剧本里第一次出现的顺序（同 dlgconvert）。
        public List<(string Lang, string Text)> Locs = [];
        /// 5.0 做不到的写法（触发器的 radius / hit / free / door…），和编辑器多挡的没有 trader 行（NoTrader）：有一条就不转、一个文件都不写。
        public List<string> Errors = [];
        /// 认不出、原样留成注释的行，读 / 写时丢掉的写法（anim、actor…）：照常能转，逐条列给作者看。
        public List<string> Warnings = [];
        /// 任务 id 换任务名时读不动的任务文件（「文件名: 原因」）：跳过了，那几份里的任务 id 原样留着。
        public List<string> QuestWarn = [];
        /// 读进来的任务文件几份；节点几个、句子几句（注释不算，同 dlgconvert 的「台词 N 句」）、触发点几条（一条线几个任务动作的已经拆开）。
        public int QuestFiles, Nodes, Lines, Triggers;
        /// 译文的语言：每种写一份 .loc（母语不算），顺序同 Locs。
        public List<string> Langs = [];
        /// 能转：是 4.1.6 的写法、没有 5.0 做不到的写法。
        public bool Ok => Old && Errors.Count == 0 && Dlg != null;
    }

    /// 转一份剧本；questFiles = 任务 id 换任务名用的任务 json（调用方按文件名 Ordinal 排好、跳过编译器的启动器），一份一份读，同 dlgconvert 的 --quests。
    public static Result FromFile(string path, IEnumerable<string> questFiles)
    {
        // 读法同 dlgconvert：File.ReadAllLines + UTF8Encoding(false)（开头的 BOM 去掉，\r\n、\n、\r 都算换行）
        var lines = File.ReadAllLines(path, new UTF8Encoding(false)).ToList();
        var r = new Result { Stem = Path.GetFileNameWithoutExtension(path), Old = ScriptRead.IsOld(lines) };
        if (!r.Old) return r;
        var quests = Aliases(questFiles, r);
        var parser = new OldDlgParser();
        var doc = parser.Parse(lines);
        Count(doc, r);
        r.Errors.AddRange(parser.Errors);
        // 编辑器自己多挡的一样：没有能用的 trader 行（有文件头没写 trader:，或者 trader 行看不懂、被丢了）。转出来 trader 是空的，
        // 一编译就停 —— 编译一份不过全都不写，别的剧本也跟着编不进内容包。挡在转换前，什么都不写；dlgconvert 不改（同 NativeLost）
        if (string.IsNullOrWhiteSpace(doc.TraderId)) r.Errors.Add(NoTrader);
        if (r.Errors.Count > 0)
        {
            r.Warnings.AddRange(parser.Warnings);
            r.Warnings.AddRange(NativeLost(lines, parser.Warnings));
            return r;
        }
        var writer = new NewDlgWriter(quests);
        r.Dlg = Unix(writer.WriteDlg(doc));
        foreach (var lang in r.Langs) r.Locs.Add((lang, Unix(writer.WriteLoc(doc, lang))));
        // 写的时候发现的（anim 丢了、一个选项几个任务）和读的时候的一起报，顺序同 dlgconvert；编辑器自己多查的一样（ch 译文）排在最后
        r.Warnings.AddRange(parser.Warnings);
        r.Warnings.AddRange(writer.Warnings);
        r.Warnings.AddRange(NativeLost(lines, parser.Warnings));
        return r;
    }

    /// 任务 id → 任务名（任务 json 的 QuestName）。读不动的（坏 JSON、被别的程序占着）跳过并记一句：dlgconvert 碰到它会整个崩掉，编辑器里不能因为一份任务文件就转不了。
    /// 读法同编辑器 / 编译器读内容包手写 json：允许尾逗号和注释（ScriptFiles.LenientJson）。
    static QuestAliases Aliases(IEnumerable<string> files, Result r)
    {
        var q = new QuestAliases();
        foreach (var f in files)
            try { q.Load(f, ScriptFiles.LenientJson); r.QuestFiles++; }
            catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException) { r.QuestWarn.Add($"{Path.GetFileName(f)}: {e.Message}"); }
        return q;
    }

    /// 「没有能用的 trader: 行」那条错误。写成记号 `{no_trader}`，网页照界面语言换成整句（lib/convert.svelte.js cvWhy → 文案 cv_why_no_trader，
    /// 同存盘拒存原因的 `{code}` 记号）：这一条是编辑器加的，转换器自己的错误照请求的语言出（Compiler.Lang）。
    public const string NoTrader = "{no_trader}";

    /// 4.1.6 的 `ch:` 译文行（同转换器认译文行的写法：整行去掉首尾空白后 `ch:` 开头）。
    static readonly Regex NativeLine = new(@"^ch:\s?(.*)$", RegexOptions.Compiled);

    /// 母语（ch）的译文行被丢掉了：转换器把 `ch:` 译文收进去，可母语写在 .dlg 里、不出 .loc，这些译文哪个文件里都没有
    /// （母语不是中文、用 `ch:` 写中文的作者，转完中文全没了），逐行警告。转换器自己已经报过的（前面没有可挂的文本、空的）不重复报；
    /// 只是编辑器多报，转出来的文件和 dlgconvert 一字不差（命令行不报这一条）。
    static IEnumerable<string> NativeLost(List<string> lines, List<string> parserWarnings)
    {
        var said = parserWarnings.Select(Lang.LineOf).Where(n => n > 0).ToHashSet();
        for (var i = 0; i < lines.Count; i++)
            if (NativeLine.Match(lines[i].Trim()) is { Success: true } m && m.Groups[1].Value.Trim().Length > 0 && !said.Contains(i + 1))
                yield return Lang.L($"第 {i + 1} 行：ch 译文 5.0 没有地方放（母语就是中文：.dlg 里写的是上面那句原文，ch 不出 .loc），已丢弃 -> {m.Groups[1].Value.Trim()}",
                    $"Line {i + 1}: 5.0 has nowhere to put a ch translation (the native language is Chinese: the .dlg holds the original line above, and ch gets no .loc); dropped -> {m.Groups[1].Value.Trim()}");
    }

    static void Count(Document doc, Result r)
    {
        r.Nodes = doc.Nodes.Count;
        r.Lines = doc.Nodes.Sum(n => n.Lines.Count(l => l.Kind != LineKind.Comment));
        r.Triggers = doc.Triggers.Count;
        r.Langs = doc.Languages.Where(l => l != Native).ToList();
    }

    /// 同 dlgconvert 写文件前那一步：写手用 AppendLine（Windows 上是 \r\n），落盘一律 \n。
    static string Unix(string text) => text.Replace("\r\n", "\n");

    /// 转出来的样子 → 页面模型：只能看的预览（Old 照样是 true —— 盘上那份还是 4.1.6 的，存盘照样拒）。
    /// 读法就是转换之后打开它的读法（ScriptFiles.Load，各 .loc 按语言排，同盘上的读法），所以预览和转完打开的一模一样。不能转时回 null。
    public static SDoc? Preview(Result r)
    {
        if (r.Dlg == null) return null;
        var locs = r.Locs.OrderBy(x => x.Lang, StringComparer.OrdinalIgnoreCase).Select(x => (x.Lang, $"{r.Stem}.{x.Lang}.loc", x.Text)).ToList();
        var sd = ScriptFiles.Load(locs, r.Dlg, r.Stem);
        sd.Old = true;
        return sd;
    }

    /// 转出来的剧本用到的素材（「从 4.1.6 导入」时连剧本一起拷）：（子文件夹, 名字）——
    /// backgrounds 节点 / 句子的背景；audio 句子的语音、节点的 BGM；choices 抉择窗的「键_yes.png」「键_no.png」（插件 ChoiceWindow 按这两个名字读）。
    /// 读法是编译器那一份（DlgParser 读转出来的文字）：编译时查的就是这些名字。视频的海报图（同名图片）在 ScriptAssets 里按源头有没有另补。
    public static List<(string Folder, string Name)> Used(Result r)
    {
        var list = new List<(string Folder, string Name)>();
        if (r.Dlg == null) return list;
        // `bg none` 不是文件，不拷
        void Add(string folder, string? name) { if (!string.IsNullOrWhiteSpace(name) && !(folder == "backgrounds" && NoBg.Is(name))) list.Add((folder, name.Trim())); }
        foreach (var n in new DlgParser().Parse(r.Stem, LinesOf(r.Dlg)).Nodes)
        {
            Add("backgrounds", n.Bg);
            Add("audio", n.Bgm);
            foreach (var l in n.Lines)
            {
                Add("backgrounds", l.Bg);
                Add("audio", l.Audio);
                if (l.ConfirmKey is { Length: > 0 } key) { Add("choices", key + "_yes.png"); Add("choices", key + "_no.png"); }
            }
        }
        return list;
    }

    /// 按行切，同 File.ReadAllLines（最后那个换行后面不算一行）：编译器读盘上那份就是这么读的。
    static List<string> LinesOf(string text)
    {
        var lines = text.Split('\n').ToList();
        if (lines.Count > 0 && lines[^1].Length == 0) lines.RemoveAt(lines.Count - 1);
        return lines;
    }
}
