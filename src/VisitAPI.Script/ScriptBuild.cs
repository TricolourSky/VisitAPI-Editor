using System.Text;
using System.Text.Json;
using VisitAPI.Compiler;
using VisitAPI.Packs;

namespace VisitAPI.Script;

/// 保存即编译：工作区里所有剧本一起编进选中的内容包，编法就是编译器那一份（Build）；有一份有错就一个文件都不写，游戏里保持上一次编的。
/// 写盘不留备份（编出来的随时能重编，备份的是剧本本身），整批换、中途失败就退回（Swap）；包里一张产出清单，只删自己写过、这次没产出的文件。
public static class ScriptBuild
{
    /// 产出清单：内容包根目录的这个文件（服务端只读各子目录的 json，不读根上这个）。
    const string Manifest = "editor-build.json";
    /// 编译器会产出的目录（`Build.Outputs` / `NewOutputs`）。⚠️ 编译器加了产出目录这里要跟着加：不在这里的写是写了，
    /// 下次不再产出时却删不掉（清理只认这几个目录），比如删掉一条「让任务失败」的触发点，旧的 fail\X.json 会一直留着。
    static readonly string[] OutDirs = ["dialogue", "zones", "media", "finish", "confirm", "standing", "talk", "fail", "screens", "scene"];
    /// 提示小窗编出来的也放包里 hints\（ScriptHints）。不进 OutDirs：那几个目录按「目录\剧本名.json」认产出，
    /// hints\ 里的文件名是作者起的，只认清单上记着的（Ours），手写的 json 不碰。
    const string HintDir = "hints";
    static readonly Encoding Utf8 = new UTF8Encoding(false);

    public sealed class Note { public string Text { get; set; } = ""; public string? Node { get; set; } public int? Trig { get; set; } }
    public sealed class Script
    {
        public string File { get; set; } = "";
        public List<Note> Errors { get; set; } = [];
        public List<Note> Warnings { get; set; } = [];
        /// 商人是原版商人、文件头没写 addon：问题清单提醒一句「在对话页打开存一次」（不拦）。
        public bool NoAddon { get; set; }
    }
    public sealed class Outcome
    {
        /// 全过、已写进内容包。
        public bool Ok { get; set; }
        /// 没编：no_pack（选中的任务库不是内容包）/ no_scripts。
        public string? Skipped { get; set; }
        /// 读写文件时出的盘上的错：写盘时出错（编是编过了），或者编之前读不动 hints / npcs（被占着、没权限，这时没编），
        /// 或者编的时候读不动剧本 / 译文（「剧本文件名: 原因」，这时一个文件都没写）。
        public string? Failed { get; set; }
        public string Pack { get; set; } = "";
        public List<Script> Scripts { get; set; } = [];
        /// 剧本之外的核对（NPC 互动要的节点还在不在…），只提醒，不拦。
        public List<string> Notes { get; set; } = [];
        /// 提示小窗（hints\*.hints）的提醒（地图名不在名单里…），只提醒，不拦。写错的在 Scripts 里（文件名是那份 .hints）。
        public List<string> HintNotes { get; set; } = [];
        /// 每个目录编出几个文件（吊牌上那张清单）。
        public Dictionary<string, int> Ledger { get; set; } = [];
        public int Written { get; set; }
        public int Same { get; set; }
        public int Deleted { get; set; }
    }

    /// 保存即编译一次：stock = 商人 id → 是不是原版商人（FileApi 给，判法同对话页存盘补 addon），不给就不查。
    public static Outcome Run(string scriptDir, string packDir, Func<string, bool>? stock = null)
    {
        var o = new Outcome { Pack = Path.GetFileName(Path.TrimEndingDirectorySeparator(packDir)) };
        if (!File.Exists(Path.Combine(packDir, "pack.json"))) { o.Skipped = "no_pack"; return o; }
        var files = Scripts(scriptDir);
        if (files.Count == 0) { o.Skipped = "no_scripts"; return o; }
        // 先编提示小窗（包里手写的 hints\*.hints）：「对话结束弹」的记号要交给下面对话的编译
        var built = ScriptHints.Run(packDir, o.Pack, files);
        // 包里手写的 hints / npcs 先读：有一份被别的程序占着、没权限读，就照写盘出错说（failed），一个文件都不写。
        // hints\*.json 只读手写的：旁边有同名 .hints 的以这次编的为准；清单上记着的是上一次编出来的（.hints 删了的话它这次就删，记号不能再认）
        var listed = Listed(packDir);
        var hints = JsonItems(Path.Combine(packDir, HintDir), out var why, f => ScriptHints.HasSource(f) || listed.Contains(Path.Combine(HintDir, Path.GetFileName(f))));
        var npcs = JsonItems(Path.Combine(packDir, "npcs"), out var why2);
        if ((built.Failed ?? why ?? why2) is { } unreadable) { o.Failed = unreadable; return o; }
        var inp = Inputs(scriptDir, packDir, hints, built.Marks);
        if (Compile(files, inp, o, stock) is not { } results) return o;
        o.Notes.AddRange(NpcCheck(npcs, results));
        o.HintNotes.AddRange(built.Notes);
        // .hints 写错的照剧本的错说（问题清单上「文件名 · 第 N 行：…」），同样整批不写
        foreach (var (file, errors) in built.Problems) o.Scripts.Add(new Script { File = file, Errors = errors.Select(e => new Note { Text = e }).ToList() });
        if (results.Any(r => r.Errors.Count > 0) || built.Problems.Count > 0) return o;
        foreach (var r in results) foreach (var (p, _) in r.Files) o.Ledger[Top(p)] = o.Ledger.GetValueOrDefault(Top(p)) + 1;
        if (built.Files.Count > 0) o.Ledger[HintDir] = built.Files.Count;
        // 写盘整批换（Swap）：失败时换上的都退回去，Failed 说清楚包里现在是什么样；比对旧文件时就读不动的，还一个都没写
        try { o.Failed = Write(packDir, results, built.Files, o); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { o.Failed = NotWritten(e.Message, true); }
        o.Ok = o.Failed == null;
        return o;
    }

    /// 每份剧本编一遍，编译器说的「第 N 行」换成节点（Describe）。剧本 / 译文读不动（被别的程序占着、没权限、编到一半被删）就照写盘出错说：
    /// Failed =「编哪一份时出的事: 原因」（原因里带着读不动的那个文件 —— 编一份剧本也要读同目录别的剧本，所以两个名字可能不一样），回 null、一个文件都不写。
    static List<BuildResult>? Compile(List<string> files, BuildInputs inp, Outcome o, Func<string, bool>? stock)
    {
        var results = new List<BuildResult>();
        foreach (var f in files)
            try
            {
                var r = Build.One(f, inp);
                o.Scripts.Add(Describe(f, r, stock));
                results.Add(r);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                o.Scripts.Clear();   // 同读不动 hints 那种：没编完，不列半截
                o.Failed = $"{Path.GetFileName(f)}: {e.Message}";   // 网页中英两种界面都直接显示它（b_io），用半角冒号
                return null;
            }
        return results;
    }

    static string Top(string rel) => rel.Split(Path.DirectorySeparatorChar)[0];

    /// 编译器编出来的启动器任务文件：quests\<剧本名>_starter.json（编译器 Build.Outputs），剧本名就是 24 位商人 id（只编这种名字的剧本，见 Scripts）。
    /// ⚠️ 只认这个样子：作者自己起名的 xxx_starter.json 是普通任务文件，按「_starter.json 结尾」认会让它从任务页整份消失。
    /// 编辑器各处都用这一个（QuestStore、QuestApi、Inputs、DlgLinks、ScriptQuests、Ours）；传文件名、带目录的路径都行。
    public static bool IsStarter(string file)
    {
        var name = Path.GetFileName(file);
        return name.EndsWith(StarterTail, StringComparison.OrdinalIgnoreCase) && ScriptSave.Hex24.IsMatch(name[..^StarterTail.Length]);
    }

    const string StarterTail = "_starter.json";

    /// 工作区顶层、文件名是 24 位商人 id 的 .dlg（跨剧本跳转按商人 id 找文件，别的名字编进去也接不上）。
    internal static List<string> Scripts(string scriptDir) =>
        !Directory.Exists(scriptDir) ? [] : Directory.GetFiles(scriptDir, "*.dlg")
            .Where(f => f.EndsWith(".dlg", StringComparison.OrdinalIgnoreCase) && ScriptSave.Hex24.IsMatch(Path.GetFileNameWithoutExtension(f)))
            .OrderBy(f => f, StringComparer.OrdinalIgnoreCase).ToList();

    /// 编译器要的几样，全在内容包里：剧本在工作区（scripts\），任务在 quests\（跳过上一次编出来的启动器），海报在 images\dialogue\，
    /// 语音 / BGM 在 audio\、抉择图在 images\choices\（编译器查文件在不在），提示记号在 hints\（hints，Run 先读好的）。
    /// 包名 = 包文件夹名（同 Outcome.Pack）：加话剧本（addon）的 id 按「包名/剧本名」算，没有包名编译器报错。
    static BuildInputs Inputs(string scriptDir, string packDir, List<JsonElement> hints, Dictionary<string, Dictionary<string, List<string>>> built)
    {
        var images = Path.Combine(packDir, PackLayout.DialogueImages);
        var audio = Path.Combine(packDir, PackLayout.Audio);
        var choices = Path.Combine(packDir, PackLayout.ChoiceImages);
        return new BuildInputs
        {
            ScriptDir = scriptDir, QuestDir = Path.Combine(packDir, "quests"),
            SkipQuestFile = IsStarter,
            ImageDir = Directory.Exists(images) ? images : null,
            AudioDir = Directory.Exists(audio) ? audio : null,
            ChoiceDir = Directory.Exists(choices) ? choices : null,
            HintMarks = HintMarks(hints, built),
            PackName = Path.GetFileName(Path.TrimEndingDirectorySeparator(packDir)),
        };
    }

    /// 「对话结束弹」的记号：这次从 .hints 编出来的（built），加上包里 hints\*.json 里没有 .hints 的那些
    /// （kind = talk 的条目带着 trader（剧本名）/ node / reached）。
    static Dictionary<string, Dictionary<string, List<string>>> HintMarks(List<JsonElement> hints, Dictionary<string, Dictionary<string, List<string>>> built)
    {
        var all = new Dictionary<string, Dictionary<string, List<string>>>(StringComparer.Ordinal);
        void Add(string script, string node, IEnumerable<string> reached)
        {
            if (!all.TryGetValue(script, out var nodes)) all[script] = nodes = new(StringComparer.Ordinal);
            if (!nodes.TryGetValue(node, out var vars)) nodes[node] = vars = [];
            vars.AddRange(reached);
        }
        foreach (var (script, nodes) in built) foreach (var (node, vars) in nodes) Add(script, node, vars);
        foreach (var h in hints)
            if (QuestKinds.Str(h, "kind") == "talk" && QuestKinds.Str(h, "trader") is { } script && QuestKinds.Str(h, "node") is { } node
                && QuestKinds.Str(h, "reached") is { } v) Add(script, node, [v]);
        return all;
    }

    /// NPC 互动从剧本的某个节点开始（npcs\*.json 的 point，npcs 是 Run 先读好的）：节点改名 / 删了，起点就对不上，搭话会从剧本开头开始。只提醒。
    static IEnumerable<string> NpcCheck(List<JsonElement> npcs, List<BuildResult> results)
    {
        var ok = results.Where(r => r.Errors.Count == 0).ToDictionary(r => r.Name, r => r.StartPoints, StringComparer.OrdinalIgnoreCase);
        foreach (var n in npcs)
            if (QuestKinds.Str(n, "trader") is { } script && QuestKinds.Str(n, "point") is { } point && ok.TryGetValue(script, out var points) && !points.Contains(point))
                yield return Lang.L($"NPC 互动要从 {script}.dlg 的 <{QuestKinds.Str(n, "node")}> 开始，这个节点不在了（改名或删了）：搭话会从剧本开头开始",
                    $"An NPC interaction starts at <{QuestKinds.Str(n, "node")}> in {script}.dlg, but that node is gone (renamed or deleted): talking to the NPC will start from the beginning of the script");
    }

    /// 包里某个目录（hints / npcs）里每份 json 数组的条目。写坏的（不是 JSON）跳过；读不动的（被别的程序占着、没权限）
    /// 记进 why（第一份的原因），Run 照「写盘出错」回 failed、一个文件都不写。
    static List<JsonElement> JsonItems(string dir, out string? why, Func<string, bool>? skip = null)
    {
        var list = new List<JsonElement>();
        why = null;
        if (!Directory.Exists(dir)) return list;
        foreach (var f in Directory.GetFiles(dir, "*.json").Where(f => skip?.Invoke(f) != true).OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
            try
            {
                using var doc = JsonDocument.Parse(ScriptFiles.Json(f), ScriptFiles.LenientJson);
                if (doc.RootElement.ValueKind == JsonValueKind.Array) list.AddRange(doc.RootElement.EnumerateArray().Select(e => e.Clone()));
            }
            catch (JsonException) { }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { why ??= e.Message; }
        return list;
    }

    /// 编译器说的「第 N 行」换成节点 / 触发点，问题清单点一下就跳过去；顺带看商人是不是原版商人、文件头写没写 addon（Script.NoAddon：
    /// 4.1.6 导入、任务页挂接写出来的原版商人剧本不带 addon，服务端当整段对话挂不上，游戏里永远出不来）。
    static Script Describe(string file, BuildResult r, Func<string, bool>? stock)
    {
        var lines = File.ReadAllLines(file, Utf8);
        var d = new DlgParser().Parse(r.Name, lines);
        Note Locate(string text)
        {
            var ln = Lang.LineOf(text);
            if (ln == 0) return new Note { Text = text };
            var trig = d.Triggers.FindIndex(t => t.SourceLine == ln);
            var node = d.Nodes.LastOrDefault(n => n.SourceLine <= ln)?.Name;
            return new Note { Text = text, Trig = trig >= 0 ? trig : null, Node = trig >= 0 ? null : node };
        }
        return new Script { File = Path.GetFileName(file), Errors = r.Errors.Select(Locate).ToList(), Warnings = r.Warnings.Select(Locate).ToList(),
            NoAddon = !d.Addon && stock?.Invoke(d.TraderId) == true };
    }

    /// 写进内容包：内容一样的不碰；要写的、要删的、产出清单一起交给 Swap 整批换。要删的 = 上一次清单上有、这次没产出的
    /// （比如删光了抉择窗，旧的 confirm\X.json 不能留着），也算上「产出目录\剧本名.json」这种本来就该由编译产出的文件
    /// （第一次编、还没有清单时也认得出来，见 Previous）。别的名字的一律不碰（zones\ 里作者自己的区域文件）。回 null = 写好了，不然回页面上那句。
    static string? Write(string packDir, List<BuildResult> results, List<(string Path, string Text)> hints, Outcome o)
    {
        var want = results.SelectMany(r => r.Files).Concat(hints).ToDictionary(f => f.Path, f => f.Text, StringComparer.OrdinalIgnoreCase);
        var batch = new List<(string Full, byte[]? Bytes)>();   // Bytes 为 null = 删掉
        foreach (var (rel, text) in want)
        {
            var full = Path.Combine(packDir, rel);
            var bytes = Utf8.GetBytes(text);
            if (File.Exists(full) && File.ReadAllBytes(full).AsSpan().SequenceEqual(bytes)) o.Same++;
            else batch.Add((full, bytes));
        }
        var written = batch.Count;
        foreach (var rel in Previous(packDir, results.Select(r => r.Name)).Where(b => !want.ContainsKey(b)))
            if (File.Exists(Path.Combine(packDir, rel))) batch.Add((Path.Combine(packDir, rel), null));
        var deleted = batch.Count - written;
        var manifest = Build.Text(new Dictionary<string, object?>
        {
            ["_"] = "VisitAPI 编辑器编出来的文件（保存即编译）。别手改这些文件，下次保存会重新生成；这张清单只用来删掉不再产出的文件。",
            ["files"] = want.Keys.Select(k => k.Replace('\\', '/')).OrderBy(k => k, StringComparer.Ordinal).ToList(),
        });
        var mpath = Path.Combine(packDir, Manifest);
        if (!File.Exists(mpath) || File.ReadAllText(mpath, Utf8) != manifest) batch.Add((mpath, Utf8.GetBytes(manifest)));
        if (Swap(batch) is { } failed) return failed;
        o.Written = written; o.Deleted = deleted;
        return null;
    }

    /// 一批文件整批换：先全写成临时文件 → 要被盖 / 删的旧文件各留一份 → 逐个换；哪一步失败就把换过的按留的那份退回去。
    /// 临时文件和留的旧文件最后都删掉（服务端只读 *.json，读不到这两种）。回 null = 全换上了，不然回页面上那句（NotWritten）。
    static string? Swap(List<(string Full, byte[]? Bytes)> batch)
    {
        const string Tmp = ".editor-build.tmp", Old = ".editor-build.old";
        var kept = new HashSet<string>(StringComparer.OrdinalIgnoreCase);   // 留了旧的那份的
        var done = new List<string>();                                        // 换过的（退回时倒着来）
        string? why = null;
        try
        {
            foreach (var (full, bytes) in batch.Where(b => b.Bytes != null))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(full)!);
                File.WriteAllBytes(full + Tmp, bytes!);
            }
            foreach (var (full, _) in batch.Where(b => File.Exists(b.Full)))
            {
                File.Copy(full, full + Old, true);
                File.SetAttributes(full + Old, FileAttributes.Normal);   // 只读的旧文件抄出来也是只读，最后会删不掉
                kept.Add(full);
            }
            foreach (var (full, bytes) in batch)
            {
                if (bytes == null) File.Delete(full); else File.Move(full + Tmp, full, true);
                done.Add(full);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { why = e.Message; }
        var back = true;
        for (var i = done.Count - 1; why != null && i >= 0; i--)
            try { if (kept.Contains(done[i])) File.Move(done[i] + Old, done[i], true); else File.Delete(done[i]); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { back = false; }
        foreach (var (full, _) in batch)
            foreach (var junk in new[] { full + Tmp, full + Old })
                try { File.Delete(junk); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        return why == null ? null : NotWritten(why, back);
    }

    /// 写盘失败时页面上那句（中英；网页两种界面都直接显示它）：back = 换上的都退回去了。
    static string NotWritten(string why, bool back) => back
        ? $"没写进去：{why}；包里还是上一次编的 / Not written (the pack still has the last build)"
        : $"没写进去：{why}；包里可能一半新一半旧，排除原因后再存一次 / Not written, and putting the old files back failed too: the pack may be half new, half old — fix the cause and save again";

    /// 内容包里 editor-build.json 清单上记着的文件（上一次保存即编译写的，相对包的路径，分隔符是本机的）；没有清单、写坏了 = 空。
    /// 章节页往 zones\ 续写区域时也看它（QuestZones.Add，所以是 public）：清单上的是编出来的，下次编译会整份重写，续写进去就没了。
    public static HashSet<string> Listed(string packDir)
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var m = Path.Combine(packDir, Manifest);
        if (File.Exists(m))
            try
            {
                using var doc = JsonDocument.Parse(File.ReadAllBytes(m));
                if (doc.RootElement.TryGetProperty("files", out var list) && list.ValueKind == JsonValueKind.Array)
                    foreach (var f in list.EnumerateArray().Select(x => x.GetString()).OfType<string>()) set.Add(f.Replace('/', Path.DirectorySeparatorChar));
            }
            catch (JsonException) { }
        return set;
    }

    /// 上一次编出来的：清单上的，加上这批剧本名下本来就会有的那几个（第一次编、还没有清单时也认得出来）。只认这几个目录里的 json，别的路径一概不碰。
    static HashSet<string> Previous(string packDir, IEnumerable<string> names)
    {
        var set = Listed(packDir);
        foreach (var n in names)
        {
            foreach (var d in OutDirs) set.Add(Path.Combine(d, n + ".json"));
            set.Add(Path.Combine("quests", n + "_starter.json"));
        }
        set.RemoveWhere(p => !Ours(p));
        return set;
    }

    /// 产出只会是「这几个目录（加 hints）/ 文件名.json」或「quests / 24 位商人 id_starter.json」（IsStarter），不带 ..、不是绝对路径。
    static bool Ours(string rel)
    {
        if (Path.IsPathRooted(rel) || rel.Contains("..")) return false;
        var parts = rel.Split(Path.DirectorySeparatorChar);
        return parts.Length == 2 && parts[1].EndsWith(".json", StringComparison.OrdinalIgnoreCase)
            && (OutDirs.Contains(parts[0], StringComparer.OrdinalIgnoreCase) || parts[0].Equals(HintDir, StringComparison.OrdinalIgnoreCase)
                || (parts[0].Equals("quests", StringComparison.OrdinalIgnoreCase) && IsStarter(parts[1])));
    }

}
