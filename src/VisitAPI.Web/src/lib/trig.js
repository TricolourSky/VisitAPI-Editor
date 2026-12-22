/* 触发点卡的规矩。
   模型就是后台的 STrig（kind / place / x y z / node / dist / enter / once / auto / accept / finish / start / fail / gate / done / prompt / zone / raw）；
   这里只做三件事：模型 ⇄ 卡上的「怎么触发 / 然后」、这一行的新语法（同后台 ScriptLines.Trig，只给人看，存盘一律后台写）、
   卡上的提醒和一句人话。不 import dlg.js（dlg.js 读模型时要用这里的 trigText，互相 import 会绕圈）；只从 optrules.js 拿状态名表
   （那个文件什么都不 import，node 单测照样直接读得动）。 */
import { STATUS_NAMES } from './optrules.js';

export const S3 = ['Sandbox', 'Sandbox_start', 'Sandbox_high'];
/* 战局地图：中心区三张在前（地形一样，一般一起勾） */
export const MAPS = [...S3, 'bigmap', 'Woods', 'Interchange', 'Shoreline', 'factory4_day', 'factory4_night', 'RezervBase', 'Lighthouse', 'TarkovStreets', 'laboratory', 'Labyrinth'];
/* 藏身处区域 = 游戏的 EAreaType（下标就是区域号）；客户端按名字认、不分大小写，认得出就并进那块区域的菜单、不看坐标 */
export const AREAS = ['Vents', 'Security', 'WaterCloset', 'Stash', 'Generator', 'Heating', 'WaterCollector', 'MedStation', 'Kitchen', 'RestSpace', 'Workbench',
  'IntelligenceCenter', 'ShootingRange', 'Library', 'ScavCase', 'Illumination', 'PlaceOfFame', 'AirFilteringUnit', 'SolarPower', 'BoozeGenerator', 'BitcoinFarm',
  'ChristmasIllumination', 'EmergencyWall', 'Gym', 'WeaponStand', 'WeaponStandSecondary', 'EquipmentPresetsStand', 'CircleOfCultists'];
export const WIDE = '2000';          /* 「进图 N 秒就算」新放的大框半径；现有的 400 / 500 不动 */
export const ACTS = ['node', 'start', 'finish', 'accept', 'fail'];
const QACTS = ['accept', 'finish', 'start', 'fail'];   /* 后台写的顺序（ScriptLines.Trig） */
const STN = STATUS_NAMES.slice(0, 6);   /* 卡上点得到的 6 种状态 */
/* 坐标只认编译器认的写法（-?[\d.]+ 而且是一个数）；`+3`、`1e2` 编译器读不出来 */
const NUM = '-?(?:\\d+\\.?\\d*|\\.\\d+)', COORD = new RegExp(`^${NUM}$`);
export const isCoord = v => COORD.test(String(v ?? '').trim());
/* 半径 / 秒数写成后台读回来的那个样子（同 ScriptLines.Number）：3.0 → 3、.5 → 0.5、1e2 → 100 */
export const num = s => { const v = String(s ?? '').trim(); return v !== '' && Number.isFinite(+v) ? String(+v) : v; };

export const isArea = p => AREAS.some(a => a.toLowerCase() === String(p || '').toLowerCase());
/* 藏身处按区域判的点（地点是区域名）：并进那块区域的菜单、坐标不看；不是区域名的藏身处点按坐标（脚底离坐标多远） */
const hidArea = t => t.kind === 'hideout' && isArea(t.place);
export const hasXy = t => t.x != null && t.y != null && t.z != null;
/* 藏身处区域点：游戏里不看坐标，编译器要有（没有整行不出）—— 补 0, 0, 0；「进藏身处 N 秒」不用 */
export const hidFill = t => { if (hidArea(t) && t.enter === '' && !hasXy(t)) [t.x, t.y, t.z] = ['0', '0', '0']; };

/* 这一行做什么；一条线只做一件事。都没写 = 只是一个有名字的区域（给任务的「到达」目标用），''。
   _act：卡上刚点了「接 / 完成 / 失败」、任务还没选的那一会儿记着它（只在页面上，后台不认这个字段） */
export const actOf = t => t.node ? 'node' : QACTS.find(k => t[k]) || t._act || '';
export const questOf = t => QACTS.map(k => t[k]).find(Boolean) || '';
/* 开对话的点打开哪个节点（`-> @start` = 剧本入口） */
export const opensNode = (doc, t) => t.node === '@start' ? doc.start : t.node;
/* 完成任务时用的是任务自己的「到达」目标：写了区域名、而且那条任务有到达目标指着它（同编译器 ZoneEmitter.FinishField）。
   kind：undefined = 分类还没读到（写了区域名先当是，免得卡片跳来跳去）；null = 任务库里没有这条（编译器当它没有到达目标） */
export const isVisit = (t, kind) => !!(t.finish && t.zone && (kind === undefined || (kind && kind.visit.some(v => v[1] === t.zone))));
/* 走进去就算的框：开始章节、给到达目标打勾、只是一个区域 —— 没有按 F，也不能「走到就弹」 */
export const isBox = (t, kind) => ['start', ''].includes(actOf(t)) || isVisit(t, kind);

/* 卡上的「怎么触发」：A 组 look / auto / enter，框 walk / wide（半径 ≥ 300 又写了 enter 才算盖住整张图；
   框写了 enter 但半径小 = 手写的「开打 N 秒后才放的小框」，算 walk，卡上另外说延迟） */
export function howOf(t, box){
  if (box) return t.enter !== '' && Number(t.dist) >= 300 ? 'wide' : 'walk';
  return t.enter !== '' ? 'enter' : t.auto ? 'auto' : 'look';
}
/* 换「怎么触发」：换成大框时记下原来的坐标、半径和秒数（_xy），换回来还原。作者中途粘过 / 填过坐标，坐标就不还原；填过半径，半径就不还原
   （见 pasteF11 / 卡上的输入）。手写的「开打 N 秒后才放的小框」换回小框时延迟也回来。本来就是大框（≥ 300）的不动坐标，没坐标的补 0, 0, 0 */
export function setHow(t, h){
  let late = '';
  if (h === 'wide' && !(Number(t.dist) >= 300)){ t._xy = aside(t); [t.x, t.y, t.z, t.dist] = ['0', '0', '0', WIDE]; }
  else if (h !== 'wide' && t._xy){
    const s = t._xy;
    if (s.xy !== false) [t.x, t.y, t.z] = [s.x, s.y, s.z];
    if ('dist' in s) t.dist = s.dist;
    late = s.enter || ''; delete t._xy;
  }
  if (h === 'wide' && !hasXy(t)) [t.x, t.y, t.z] = ['0', '0', '0'];
  t.auto = h === 'auto';
  t.enter = h === 'enter' || h === 'wide' ? (t.enter || '15') : h === 'walk' ? late : '';
  hidFill(t);
}
/* 换成大框时放到一边的东西。已经放过一次（大框里把半径改到 300 以下、卡片跳成小框，再点大框）：原来的坐标还在那里，不拿眼下的 0, 0, 0
   盖掉 —— 除非作者中途给了新坐标（xy = false），那就记新的；半径、秒数同理，作者填过的记填的 */
function aside(t){
  const s = t._xy, fresh = {x:t.x, y:t.y, z:t.z, dist:t.dist, enter:t.enter};
  if (!s) return fresh;
  return {...fresh, ...(s.xy !== false ? {x:s.x, y:s.y, z:s.z} : {}), ...('dist' in s ? {dist:s.dist} : {}), enter:s.enter ?? fresh.enter};
}
/* 「然后」换了组（开对话 ⇄ 开始章节…）：换进框那一组时，进图 N 秒的变成「进图 N 秒就算」（大框），别的变成「走进去就算」；
   换回开对话那一组时，把大框之前的坐标还原。was = 换之前是不是框：本来就是框的不动（手写的「开打 N 秒后才放的小框」换个任务、
   重选一下到达目标，不能变成整张图的大框） */
export function fixHow(t, box, was){
  if (box && was) return;
  if (box) setHow(t, t.enter !== '' ? 'wide' : 'walk');
  else if (t._xy) setHow(t, (t._xy.enter ?? t.enter) !== '' ? 'enter' : t.auto ? 'auto' : 'look');
}
/* 「完成任务」换任务时分类还没读到（还没存进任务库的新任务）记下的 _pv（TrigEdit）：分类到了就收尾 —— 按换之前那条任务的分类
   填 / 留区域名，再按换之前是不是框定「怎么触发」。卡片开着由它的 $effect 调；存完任务库以后对话页把整份剧本挂着的一起收掉，
   卡片关着也一样。收掉了回 true */
export function settlePv(t, kind, kindOf){
  const pv = t._pv;
  if (!pv || kind === undefined || actOf(t) !== 'finish') return false;
  delete t._pv;
  pickVisit(t, kind, pv.was !== undefined ? pv.was : pv.from ? kindOf(pv.from) : undefined);
  fixHow(t, isBox(t, kind), pv.box);
  return true;
}
/* 完成任务：任务有自己的到达目标就默认用第一个（区域名跟着填），没有就「触发时直接完成」。was = 换之前那条任务的分类：
   区域名不是它的到达目标的（作者自己填给别的任务用的），换任务时不动；undefined = 不知道，照换 */
export function pickVisit(t, kind, was){
  if (t.zone && was !== undefined && !(was?.visit || []).some(v => v[1] === t.zone)) return;
  const v = kind?.visit?.[0]; t.zone = v ? v[1] : '';
}
/* 换「然后」：开对话打开当前节点；开始章节换成一章；接 / 完成 / 失败之间换着用同一条任务（keepQ = false 时不带：一整章不能拿去完成 / 失败）。
   区域名：开对话的点不能有；从「完成任务」换走时，那个名字多半是任务的到达目标，也不带；别的照留。
   只触发一次只对开对话：换走时放到一边（_once，只在页面上），换回开对话时还原 */
export function setAct(t, act, cur, chap, keepQ = true){
  const q = keepQ ? questOf(t) : '', zone = act === 'node' || t.finish ? '' : t.zone;
  for (const k of ['node', ...QACTS]) t[k] = '';
  t.zone = zone; t._act = act;
  if (act !== 'node' && t.once){ t._once = true; t.once = false; }
  if (act === 'node' && t._once){ t.once = true; delete t._once; }
  if (act === 'node') t.node = cur;
  else if (act === 'start') t.start = chap;
  else t[act] = q;
}

/* ── 这一行的新语法：同后台 ScriptLines.Trig（头单空格：类型 图 坐标 enter 半径 once；后面两个空格：去向 auto if done "提示语" zone） ── */
/* 任务 id → 文件头的别名（同后台 ScriptWrite.Ctx.Alias：先按别名在文件头的顺序，id 不分大小写） */
export function aliasOf(doc){
  const m = new Map();
  for (const a of [...(doc.aliasOrder || []), ...Object.keys(doc.alias || {})]){ const q = doc.alias?.[a]; if (q && !m.has(q.toLowerCase())) m.set(q.toLowerCase(), a); }
  return id => m.get(String(id).toLowerCase()) ?? id;
}
/* 同后台 Ctx.TrigAliases：原文里动作那一截（`-> accept X` 的 X）、门那一截各自写的就是这个 id 的照写 id，别的换别名
   （编译器拿动作那一截原文当区域 / 启动器 id 的种子）。只看各自那一截：注释里、另一截里写着同一个 id 不算。
   返回 [动作那一截, 门那一截] 两个换法，给 trigText */
const spelledIn = (raw, re) => { const m = re.exec(noComment(raw)); return m ? m[1] : null; };
export function aliasKeep(al, raw){
  const keep = s => id => s && s.toLowerCase() === String(id).toLowerCase() ? id : al(id);
  return [keep(spelledIn(raw, /->\s+(?:accept|finish|start|fail)\s+(\S+)/)), keep(spelledIn(raw, /(?:^|\s)if\s+([^=\s]+)/))];
}
/* 行尾注释从哪起：引号外第一个 #（同编译器 DlgParser.NoComment / 后台 Ctx.TailComment 的判法）；没有 = -1 */
function commentAt(s){
  let q = false;
  for (let i = 0; i < s.length; i++){ if (s[i] === '"') q = !q; else if (s[i] === '#' && !q) return i; }
  return -1;
}
/* 同编译器 DlgParser.NoComment：注释去掉；引号里的字换成空格（提示语里写的「-> accept」「if」不算） */
function noComment(raw){
  const s = String(raw ?? ''), at = commentAt(s); let q = false, out = '';
  for (const ch of at < 0 ? s : s.slice(0, at)){ if (ch === '"') q = !q; out += q ? ' ' : ch; }
  return out;
}
/* 同后台 Ctx.TailComment：原文的行尾注释连同前面两个空格 —— 改了这一行，后台照样接回去 */
export function tailComment(raw){
  const s = String(raw ?? ''), at = commentAt(s);
  return at < 0 ? '' : '  ' + s.slice(at).trimEnd();
}
const gateLeft = (g, al) => { const eq = g.indexOf('='); return eq < 0 ? al(g) : al(g.slice(0, eq)) + g.slice(eq); };
/* 节点名正好叫 start / accept / finish / fail：`-> 节点` 放到最后（编译器见到 `-> start 下一个词` 会当成开始章节） */
const KEYNODE = ['start', 'accept', 'finish', 'fail'];
/* al：任务 id 的写法，一个函数，或 aliasKeep 给的 [动作那一截, 门那一截] */
export function trigText(t, al = x => x){
  const [act, gal] = Array.isArray(al) ? al : [al, al];
  const head = [t.kind, t.place], last = KEYNODE.includes(t.node);
  if (hasXy(t)) head.push(`(${t.x}, ${t.y}, ${t.z})`);
  if (t.enter) head.push(`enter ${num(t.enter)}s`);
  if (t.dist) head.push('r' + num(t.dist));
  if (t.once) head.push('once');
  const tail = [];
  if (t.node && !last) tail.push('-> ' + t.node);
  for (const k of QACTS) if (t[k]) tail.push(`-> ${k} ${act(t[k])}`);
  if (t.auto) tail.push('auto');
  if (t.gate) tail.push('if ' + gateLeft(t.gate, gal));
  if (t.done) tail.push('done ' + t.done);
  if (t.prompt) tail.push(`"${t.prompt}"`);
  if (t.zone) tail.push('zone ' + t.zone);
  if (last) tail.push('-> ' + t.node);
  return head.join(' ') + (tail.length ? '  ' + tail.join('  ') : '');
}

/* ── 门：`任务=状态/状态`。卡上点的是 6 种（名字或 0～5 的数字都认）；别的状态（Expired、6～10…）原样留着，一起写回。
   数字照编译器的读法（QuestStatuses.Index 用 int.TryParse）：`00`、`+0` 也是未解锁 ── */
function stIndex(s){
  s = String(s).trim();
  if (/^[+-]?\d+$/.test(s)){ const v = parseInt(s, 10) || 0; return v >= 0 && v <= 5 ? v : -1; }   /* || 0：`-0` 也是 0 */
  return STN.findIndex(n => n.toLowerCase() === s.toLowerCase());
}
const gateParts = t => t.gate ? (t.gate.split('=')[1] ?? 'Started').split('/').map(s => s.trim()).filter(Boolean) : [];
export const gateQ = t => t.gate ? t.gate.split('=')[0] : '';
export const gateS = t => gateParts(t).map(stIndex).filter(k => k >= 0);
export const gateX = t => gateParts(t).filter(s => stIndex(s) < 0);
export const gateOf = (q, s, x = []) => q ? q + '=' + [...[...s].sort((a, b) => a - b).map(k => STN[k]), ...x].join('/') : '';

/* F11 那一行：「[coord] (x, y, z)  location=地图」。三个数都要是编译器认的写法；藏身处（location=hideout）只挪点；
   地图不在勾着的里头就换成它（中心区换成三张）。作者给了新坐标，大框之前记的旧坐标作废 */
const F11 = new RegExp(`\\(\\s*(${NUM})\\s*,\\s*(${NUM})\\s*,\\s*(${NUM})\\s*\\)(?:.*?location=(\\w+))?`);
export function pasteF11(t, v){
  const m = F11.exec(v); if (!m) return false;
  [t.x, t.y, t.z] = [m[1], m[2], m[3]]; if (t._xy) t._xy.xy = false;
  if (m[4] && /^hideout$/i.test(m[4])){ if (t.kind !== 'hideout'){ t.kind = 'hideout'; t.place = 'IntelligenceCenter'; } }
  else if (m[4]){ const l = t.kind === 'raid' ? t.place.split(',').filter(Boolean) : []; t.kind = 'raid'; if (!l.includes(m[4])) t.place = (S3.includes(m[4]) ? S3 : [m[4]]).join(','); }
  return true;
}
/* 只认不改：F11 那一行里的坐标和地图名（没写 location= 的地图是 ''）。提示窗页用：它的模型不是触发点那一份，认法还是上面这一条 */
export const readF11 = v => { const m = F11.exec(v); return m ? {x:m[1], y:m[2], z:m[3], map:m[4] || ''} : null; };

/* 完成任务会怎么完成（同编译器 ZoneEmitter.FinishField + QuestKinds）：到达打勾 / 只靠对话 / 最后一步是对话 / 有真目标只在可交时交；
   一整章（不行）；任务库里查不到（编译器按有真目标处理）；分类还没读到（先不说） */
export function finishKind(t, kind){
  if (!t.finish) return '';
  if (isVisit(t, kind)) return 'visit';
  if (kind === undefined) return '';
  if (kind === null) return 'unknown';
  if (kind.chapter) return 'chapter';
  return kind.handIn ? 'real' : kind.real ? 'mixed' : 'talk';
}
/* 卡上的提醒，[级别, 文案键, 参数…]；都不拦保存（接章节 / 完成一整章 / 开对话写区域名 / done 没写门，存的时候编译器会拦）。
   c = {doc, kind, qn, done}；done = 门那条任务的目标 id（任务库没读到是 undefined，不下结论） */
export function trigRules(t, c){
  const r = [], act = actOf(t), q = questOf(t), box = isBox(t, c.kind), h = howOf(t, box);
  if (t.kind === 'raid' && !t.place.split(',').some(Boolean)) r.push(['bad', 'tr_r_nomap']);
  if (t.kind === 'hideout' && box) r.push(['bad', 'tr_r_hidbox']);
  r.push(...xyRules(t, h, act));
  if (act !== 'node' && act !== '' && !q) r.push(['bad', 'tr_r_noq']);
  if (act === 'node' && t.node !== '@start' && !hasNode(c.doc, t.node)) r.push(['bad', 'tr_r_node', t.node]);
  else if (act === 'node' && t.node !== '@start' && isEmptyNode(c.doc.nodes[t.node])) r.push(['bad', 'tr_r_empty', t.node]);
  if (act === 'node' && t.zone && !/^[0-9a-f]{24}$/.test(t.zone)) r.push(['bad', 'tr_r_zone_dlg']);
  r.push(...questRules(t, act, q, c.kind, c.qn));
  if (t.node && QACTS.some(k => t[k])) r.push(['warn', 'tr_r_both']);
  if (box && t.auto) r.push(['warn', 'tr_r_box_auto']);
  if (act !== 'node' && t.once) r.push(['warn', 'tr_r_once']);
  if (act === 'node' && t.once && t.node === '@start') r.push(['warn', 'tr_r_once_entry']);
  if (t.done && !t.gate) r.push(['bad', 'tr_r_done']);
  else if (t.done && c.done && !c.done.includes(t.done)) r.push(['bad', 'tr_r_done_bad', c.qn(gateQ(t))]);
  if (samePrompt(t, h, c.doc)) r.push(['warn', 'tr_r_same_prompt', t.prompt || '']);
  if (Number(t.dist) > MAX_NUM || Number(t.enter) > MAX_NUM) r.push(['bad', 'tr_r_big']);
  return r;
}
const MAX_NUM = 1000000;
export const isEmptyNode = n => !!n && !String(n.npc || '').trim() && !(n.narr || []).length && !(n.opts || []).length;
/* 有没有叫这个名字的节点：只认节点表自己的键。节点表（doc.nodes）是普通对象，toString / constructor 这类名字从对象的原型上
   也读得到：拿 doc.nodes[名字] 的真假当「有」，跳到一个不存在的 <toString> 就不报断链。先照常读一次（Svelte 的代理靠这一读记下依赖：
   这个名字的节点以后加进来，用到它的地方跟着重算），再问是不是表自己的键。放在这里同 isEmptyNode：dlg.js / dlgedit.js 都 import 本文件 */
export const hasNode = (doc, name) => typeof name === 'string' && doc.nodes[name] !== undefined && Object.hasOwn(doc.nodes, name);
/* 往节点表里放一个节点：名字是 __proto__ 也放成表自己的键（直接赋值会换掉整张表的原型，Svelte 就不再跟踪它，存盘丢改动）。
   这种名字后台读剧本时整份锁成只能看（ScriptRead），这里只为能看；页面自己起的名字 okName 已经挡了 */
export const putNode = (nodes, name, n) => Object.defineProperty(nodes, name, {value:n, writable:true, enumerable:true, configurable:true});
const DEF_PROMPT = {ch:'对话', en:'Talk', jp:'話す', ru:'Поговорить', ge:'Sprechen', fr:'Parler', es:'Hablar', 'es-mx':'Hablar', it:'Parla',
  pl:'Rozmawiaj', cz:'Mluvit', sk:'Hovoriť', hu:'Beszélgetés', po:'Conversar', tu:'Konuş', ro:'Vorbește', kr:'대화'};
const menuName = (t, tr, L) => !t.prompt ? DEF_PROMPT[L] : L === 'ch' ? t.prompt : tr?.[L] || tr?.en || t.prompt;
const opened = (x, doc) => x.node === '@start' && !doc.first && !(doc.when || []).length ? doc.start : x.node;
const sameDeed = (a, b, doc) => actOf(a) === actOf(b) && opened(a, doc) === opened(b, doc) && questOf(a) === questOf(b) && !!a.once === !!b.once;
function samePrompt(t, h, doc){
  if (!hidArea(t) || h !== 'look') return false;
  const trOf = x => doc.trigTr?.[(doc.triggers || []).indexOf(x)];
  return (doc.triggers || []).some(x => x && x !== t && hidArea(x) && x.place.toLowerCase() === t.place.toLowerCase()
    && howOf(x, isBox(x)) === 'look' && !sameDeed(x, t, doc)
    && Object.keys(DEF_PROMPT).some(L => menuName(x, trOf(x), L) === menuName(t, trOf(t), L)));
}
/* 坐标：编译器只出有坐标（或「进图 N 秒」的对话 / 任务动作）的行，没坐标 = 游戏里没有这个点；战局 0,0,0 多半没量；
   按脚底判的（战局「走进去」/ 任务动作「走到就自动」、藏身处不是区域名的坐标点）半径小于 2 米：F11 记的是眼睛高度，可能走不进去
   （游戏端不改，卡上提醒） */
function xyRules(t, h, act){
  if (h === 'enter') return [];
  if (!hasXy(t)) return [['bad', t.kind === 'hideout' ? 'tr_r_noxy_h' : 'tr_r_noxy']];
  const r = [], feet = t.kind === 'hideout' ? !hidArea(t) : h === 'walk' || (h === 'auto' && act !== 'node');
  if (t.kind === 'raid' && h !== 'wide' && [t.x, t.y, t.z].every(v => Number(v) === 0)) r.push(['warn', 'tr_r_xy0']);
  if (t.kind === 'hideout' && !hidArea(t)) r.push(['warn', 'tr_r_hidxy', t.place, reachOf(t)]);
  if (feet && Number(t.dist || 0.5) < 2) r.push(['warn', 'tr_r_small']);
  return r;
}
function questRules(t, act, q, k, qn){
  const r = [], fk = act === 'finish' ? finishKind(t, k) : '';
  if (act === 'accept' && k && (k.chapter || k.chapterTask)) r.push(['bad', k.chapter ? 'tr_r_acc_chap' : 'tr_r_acc_task', qn(q)]);
  if (act === 'fail' && k && (k.chapter || k.chapterTask)) r.push(['warn', 'tr_r_fail_chap', qn(q)]);
  if (fk === 'chapter') r.push(['bad', 'tr_r_fin_chap', qn(q)]);
  /* 写变量的那几种（只靠对话完成 / 最后一步是对话 / 让任务失败）任务还没接时也记下，以后一接就算 */
  if (q && !t.gate && (act === 'fail' || fk === 'talk' || fk === 'mixed')) r.push(['warn', 'tr_r_nogate', qn(q)]);
  return r;
}

/* 走近 / 走到的距离：按 F、对话「走到就弹」、藏身处坐标点按「半径和 1 米取大」（客户端 Reach）；框和任务动作的「走到就自动」按半径
   （以坐标为中心、边长两倍半径的方块）。没写半径编译器按 0.5 算 */
export const radiusOf = t => num(t.dist) || '0.5';
/* export 给单测用，页面只在本文件里用（xyRules / distOf） */
export const reachOf = t => String(Math.max(1, Number(t.dist || 0.5)));
export const distOf = (t, h, act) => h === 'walk' || (h === 'auto' && act !== 'node' && t.kind === 'raid') ? radiusOf(t) : reachOf(t);
/* 一句人话：在哪 + 怎么触发 + 然后 + 什么时候有效。c = {T 翻译, qn 任务名, pl 地图名, area 区域名, kind, obj 到达目标名, done 目标名} */
export function trigSay(t, c){
  const box = isBox(t, c.kind), h = howOf(t, box), act = actOf(t), ha = t.kind === 'hideout' && !box ? '_h' : '';
  let s = (t.kind === 'hideout' ? c.T('tr_s_wh', c.area(t.place)) : c.T('tr_s_wr', c.pl(t.place)))
    + c.T('tr_s_' + h + ha, distOf(t, h, act), t.prompt || c.T('tr_prompt_def'), num(t.enter))
    + (h === 'walk' && t.enter ? c.T('tr_s_late', num(t.enter)) : '') + ' → ';
  /* 完成任务说哪一句：查不到的任务按有真目标说（编译器同款），一整章 / 分类还没到只说「完成」 */
  const fk = act === 'finish' ? finishKind(t, c.kind) : '', said = {unknown:'real', chapter:'finish', '':'finish'}[fk] ?? fk;
  if (act === 'node') s += t.node === '@start' ? c.T('tr_t_entry') : c.T('tr_t_node', t.node);
  else if (act === 'finish') s += c.T('tr_t_' + said, fk === 'visit' ? c.obj : c.qn(t.finish));
  else if (act) s += c.T('tr_t_' + act, c.qn(questOf(t)));
  else s += c.T('tr_t_zone', t.zone);
  if (t.gate) s += c.T('tr_s_gate', c.qn(gateQ(t)), gateS(t).map(k => c.T('st' + k)).concat(gateX(t)).join(' / '));
  if (t.done) s += c.T('tr_s_done', c.done);
  if (act === 'node' && t.once) s += c.T('tr_s_once');
  return s + c.T('tr_s_end');
}
/* 列表上那一小行的「怎么触发」 */
export function howShort(t, box, T){
  const h = howOf(t, box), ha = t.kind === 'hideout' && !box ? '_h' : '', late = h === 'walk' && t.enter ? '_late' : '';
  return T('tr_hs_' + h + ha + late, t.prompt || T('tr_prompt_def'), num(t.enter)) + (actOf(t) === 'node' && t.once ? T('tr_hs_once') : '');
}
