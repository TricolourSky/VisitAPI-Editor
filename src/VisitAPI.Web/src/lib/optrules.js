/* 选项卡的规矩：判法照编译器 NativeEmitter，卡上说的就是编出来的样子 —— 自动补的出现条件（Gates.AutoGates）、一行只能放一个
   原生任务动作（CheckOneQuestAction，接 / 交任务型 / 上交 / 改状态的守卫见 Guards.cs）、对话里完成一整章（CheckChapterFinish）。
   任务分类拿 questref.kindOf：undefined = 还没读到（先不下结论），null = 任务库里没有（编译器当它是交任务型、不是章节任务）。
   纯函数，不 import 页面的状态（node 单测直接喂模型）。 */

const ALL = [0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10];   /* 编译器认的 11 个状态（QuestStatuses.All） */
const same = (a, b) => String(a).toLowerCase() === String(b).toLowerCase();
/* 选项的任务动作，主动作在前（还没选任务的也在内）；actsOf 只要选了任务的 */
export const optActs = o => [o.act, ...(o.extraActs || [])].filter(Boolean);
const actsOf = o => optActs(o).filter(a => a.q);
const gatesOf = o => [o.gate, o.gate2].filter(g => g?.q);

/* 交任务型（先做目标再回来交，FinishQuest）：任务库里没有的也算（QuestKinds.IsHandIn） */
const handIn = k => k === null || !!k?.handIn;

/* 编译器认的 11 个状态名（QuestStatuses.Names），下标就是状态号；读的时候不分大小写。触发点卡（lib/trig.js）用前 6 个，写回文件也是这个大小写 */
export const STATUS_NAMES = ['Locked', 'AvailableForStart', 'Started', 'AvailableForFinish', 'Success', 'Fail',
  'FailRestartable', 'MarkedAsFailed', 'Expired', 'AvailableAfter', 'AutoStart'];
const NAMES = STATUS_NAMES.map(n => n.toLowerCase());
/* 门上写的状态 → 状态号，同编译器 QuestStatuses.OfGate：没写 `=` 是进行中；名字不分大小写、0～10 的数都认；认不出的那一个起后面不算。
   export 给单测用，页面只在本文件里用 */
export function gateStatuses(gate){
  const eq = String(gate).indexOf('='); if (eq < 0) return [2];
  const out = [];
  for (const p of String(gate).slice(eq + 1).split('/').filter(Boolean)){
    const s = p.trim(), k = /^[+-]?\d+$/.test(s) ? (+s >= 0 && +s <= 10 ? +s : -1) : NAMES.indexOf(s.toLowerCase());
    if (k < 0) break;
    if (!out.includes(k)) out.push(k);
  }
  return out;
}

/* 发不发原生 AcceptQuest（NativeEmitter.SendsAccept）：章节任务由服务端按顺序开、不发 —— 除非剧本里有门等着它「可接」
   （WaitsForDialogue：触发点或选项的 if 门上状态有「可接」；编译器按解析出的状态判，写数字 `=1`、小写也算）。
   export 给单测用，页面只在本文件里用 */
export function sendsAccept(doc, q, k){
  if (!k?.chapterTask) return true;
  const trig = (doc.triggers || []).some(t => t?.gate && same(t.gate.split('=')[0], q) && gateStatuses(t.gate).includes(1));
  return trig || Object.values(doc.nodes || {}).some(n => n.opts.some(o => gatesOf(o).some(g => g.kind === 'if' && same(g.q, q) && g.s.includes(1))));
}

/* 没设门时编译器自动补的出现条件：[[任务, [状态…], 哪种动作]…]。写了 always、或者自己写了 if / ifnot 的一条不补；
   交对话型 = 进行中 / 可提交，交任务型 = 可提交；接（同一行没有交）= 可接，章节任务（不发 accept）= 没做完；上交 = 进行中（写了 ifvar 的不补）。
   写了 ifvar 的接 / 交照样补（同编译器）。有一条任务的分类还没读到 → null */
export function autoGates(doc, o, kindOf){
  if (o.always || gatesOf(o).length) return [];
  const out = [], acts = actsOf(o), done = acts.filter(a => a.kind === 'complete');
  for (const a of done){ const k = kindOf(a.q); if (k === undefined) return null; out.push([a.q, handIn(k) ? [3] : [2, 3], 'complete']); }
  if (!done.length)
    for (const a of acts.filter(a => a.kind === 'accept')){ const k = kindOf(a.q); if (k === undefined) return null; out.push([a.q, sendsAccept(doc, a.q, k) ? [1] : [1, 2, 3], 'accept']); }
  if (!o.ifvar) for (const a of acts.filter(a => a.kind === 'handover')) out.push([a.q, [2], 'handover']);
  return out;
}

/* 这条选项会做的原生任务动作，各在任务处于哪些状态时做（Guards.PlanFor / StatusStep / SuccessGuard）；写变量的（交对话型、判失败）不算。
   [{q, s:[状态…], what}]；分类没读到 → null */
function questActions(doc, o, kindOf){
  const out = [];
  for (const a of actsOf(o)){
    const k = kindOf(a.q); if (k === undefined) return null;
    if (a.kind === 'accept' && sendsAccept(doc, a.q, k)) out.push({q:a.q, s:[1], what:'accept'});
    if (a.kind === 'complete' && handIn(k)) out.push({q:a.q, s:[3], what:'complete'});
    if (a.kind === 'handover' && k?.hand > 0) out.push({q:a.q, s:[2], what:'handover'});
  }
  const ss = o.setst; if (!ss?.q) return out;
  const k = kindOf(ss.q); if (k === undefined) return null;
  if (ss.v === 2 && sendsAccept(doc, ss.q, k)) out.push({q:ss.q, s:[1], what:'setstatus'});
  /* 已完成：交任务型只在可提交时交；交对话型还没接的先接再写变量（可接时那一份带一个 AcceptQuest）。一整章编译器也照这样编（再另报一条错），所以照算 */
  if (ss.v === 4 && (handIn(k) || sendsAccept(doc, ss.q, k))) out.push({q:ss.q, s:handIn(k) ? [3] : [1], what:'setstatus'});
  return out;
}

/* 出现条件把每条任务限制在哪些状态（if ∩ ifnot 的补集 ∩ 自动门，VisibleStatuses）；没限制的任务不在表里 */
function visible(doc, o, kindOf){
  const auto = autoGates(doc, o, kindOf); if (auto === null) return null;
  const m = new Map(), key = q => String(q).toLowerCase();
  const narrow = (q, s) => { const cur = m.get(key(q)); m.set(key(q), cur ? cur.filter(x => s.includes(x)) : [...s]); };
  for (const g of gatesOf(o)) narrow(g.q, g.kind === 'ifnot' ? ALL.filter(x => !g.s.includes(x)) : g.s);
  for (const [q, s] of auto) narrow(q, s);
  return m;
}

/* 有没有两个原生任务动作会落在同一份里（任务状态能同时成立）：编译器报「原版一行只能放一个任务动作」、整批不进游戏。回 [甲, 乙] 或 null。
   export 给单测用，页面只在本文件里用 */
export function clash(doc, o, kindOf){
  const acts = questActions(doc, o, kindOf), vis = acts && acts.length > 1 ? visible(doc, o, kindOf) : null;
  if (!vis) return null;
  const when = a => { const v = vis.get(String(a.q).toLowerCase()); return a.s.filter(x => !v || v.includes(x)); };
  for (let i = 0; i < acts.length; i++)
    for (let j = i + 1; j < acts.length; j++){
      const a = acts[i], b = acts[j], sa = when(a), sb = when(b);
      if (sa.length && sb.length && (!same(a.q, b.q) || sa.some(x => sb.includes(x)))) return [a, b];
    }
  return null;
}

/* 选项卡上的提醒，[级别, 文案键, 参数…]。都不拦保存：bad 的编译会拦（整批不进游戏），warn 的编得过、但多半不是作者要的。
   c = {kindOf, qn 任务名, T 翻译}。动作的名字拼进参数时用 c.T 自己的引号（英文界面里不夹中文的「」） */
export function optRules(doc, o, c){
  const r = [], x = clash(doc, o, c.kindOf), ss = o.setst;
  const what = a => c.T('oc_r_act', c.T(a.what === 'setstatus' ? 'qd_k_setst' : 'a_' + a.what), c.qn(a.q));
  /* 一个动作挂了两个任务（`complete 任务1 任务2`）：5.0 一个动作一个任务，存盘被拒、整页存不进。不用等任务分类，当场标红 */
  for (const a of actsOf(o)){ const l = String(a.q).trim().split(/\s+/); if (l.length > 1) r.push(['bad', 'oc_r_two_q', c.T('a_' + a.kind), l.map(q => c.qn(q)).join(c.T('list_sep'))]); }
  if (x) r.push(['bad', 'oc_r_clash', what(x[0]), what(x[1])]);
  for (const a of actsOf(o)) if (a.kind === 'complete' && c.kindOf(a.q)?.chapter) r.push(['bad', 'oc_r_fin_chap', c.qn(a.q)]);
  if (ss?.q) r.push(...statusRules(doc, o, ss, c));
  /* once 点了就用掉（接 / 交没做成也算），always 又让它在任务不对的状态也显示：只在有会补自动门的接 / 交 / 上交时才是把机会白白烧掉
     （没挂这些的 always 本来就不起作用，不报） */
  if (o.once && o.always && autoGates(doc, {...o, always:false}, c.kindOf)?.length) r.push(['warn', 'oc_r_once_always']);
  return r;
}

/* 还没接下的几种状态：未解锁 / 可接 / 稍后可接 / 自动开始 */
const UNTAKEN = [0, 1, 9, 10];
/* 门把这条任务限制在哪些状态（if 取交集、ifnot 去掉）；没有门管它 = 都可能 */
const gateRange = (o, q) => gatesOf(o).filter(g => same(g.q, q)).reduce((s, g) => s.filter(x => g.kind === 'ifnot' ? !g.s.includes(x) : g.s.includes(x)), ALL);

function statusRules(doc, o, ss, c){
  const r = [], k = c.kindOf(ss.q);
  if (ss.v === 4 && k?.chapter) r.push(['bad', 'oc_r_fin_chap', c.qn(ss.q)]);
  if (ss.v === 2 && k !== undefined && !sendsAccept(doc, ss.q, k)) r.push(['warn', 'oc_r_ss_task', c.qn(ss.q)]);
  /* 判失败不看任务状态（只写变量）：门没把它限制在接下以后，还没接的任务会在一接下时失败（触发点卡同款 tr_r_nogate）。
     看的是门把任务限制在哪些状态，不是有门就不提醒：`if X=可接取 setstatus X=Fail` 正是「还没接就点」 */
  if (ss.v === 5 && gateRange(o, ss.q).some(x => UNTAKEN.includes(x))) r.push(['warn', 'oc_r_fail_nogate', c.qn(ss.q)]);
  /* 让章节 / 章节任务失败：这条章节线断在这里（编译器警告，触发点卡同款 tr_r_fail_chap） */
  if (ss.v === 5 && k && (k.chapter || k.chapterTask)) r.push(['warn', 'tr_r_fail_chap', c.qn(ss.q)]);
  return r;
}

/* 「改状态 · 已完成」实际会怎样（Guards.SuccessGuard），按任务的种类说一句（最后一步是对话的混合型随时勾上那一步，不只在可提交时）；
   分类没读到、一整章（卡上已经标红）不说 */
export function successSay(doc, q, kindOf){
  const k = kindOf(q);
  if (k === undefined || k?.chapter) return null;
  if (handIn(k)) return k === null ? 'ss_k_unknown' : 'ss_k_hand';
  if (!sendsAccept(doc, q, k)) return 'ss_k_task';
  return k.real ? 'ss_k_mixed' : 'ss_k_talk';
}
