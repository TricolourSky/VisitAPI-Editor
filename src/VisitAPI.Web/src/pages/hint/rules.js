// 提示窗页的规矩：一条提示就是后台的 HintEntry（编译器 HintFile.Edit.cs），
// 页面直接改它；文件里的任务 / 目标 / 商人 / 节点是「词」（名字或 id），这里只管把词认回任务库和剧本里的那一条，认不出就原样留着。
// 这个文件不碰页面状态、不 import 文案：纯函数，改了哪条提示由调用方给。
import { S3 } from '../../lib/trig.js';

export { S3 };
export const KINDS = ['enter', 'place', 'quest', 'done', 'talk'];
export const KIND_EN = {enter:'ENTER', place:'PLACE', quest:'QUEST', done:'OBJECTIVE', talk:'TALK'};
/* 进图 / 走到某处：有地图、有 once 开关，每局最多弹一次；另外三种每个存档只弹一次 */
export const isRaid = k => k === 'enter' || k === 'place';
/* 常用的图排在前面、给名字（copy.js 的 hnM_<id>）；名单里其余的收在「更多地图」里 */
export const COMMON = [...S3, 'bigmap', 'Woods', 'Interchange', 'Shoreline', 'TarkovStreets', 'RezervBase', 'Lighthouse', 'laboratory', 'factory4_day', 'factory4_night'];
/* 游戏的语言码（译文那一行的行头）；预览固定给前四门玩家，再加这条提示写了的 */
export const LANGS = ['en', 'jp', 'ru', 'ge', 'fr', 'es', 'es-mx', 'kr', 'po', 'it', 'tu', 'cz', 'hu', 'pl', 'sk', 'ro'];
export const GAME = ['ch', 'en', 'jp', 'ru'];
/* 卡上直接给名字的六种状态（后台 statuses 的前六个），其余收在「更多」里 */
export const MAIN_ST = 6;

const lc = s => String(s ?? '').toLowerCase();
export const same = (a, b) => lc(a) === lc(b);
export const has = (list, v) => (list || []).some(x => same(x, v));

/* 存盘 / 比对用的样子：页面自己挂的字段（_ 开头：_k 便签的号、_q 目标打勾先挑的任务）不算 */
export const plain = v => JSON.stringify(v, (k, x) => k[0] === '_' ? undefined : x);

/* 新夹的一张：标题空着等人写；走到某处默认 5 米，任务状态默认「进行中」（文件里不写状态也是它） */
export const blank = kind => ({kind, maps:[], x:null, y:null, z:null, radius:kind === 'place' ? 5 : null, delay:null, gate:null, gateStatus:[],
  quest:null, questStatus:kind === 'quest' ? ['Started'] : [], condition:null, trader:null, node:null, once:false, title:'', text:'', tr:{}});
/* 换种类 = 换绳：别的种类的格子留在模型里不写进文件，换回来还在 */
export function setKind(h, k){
  h.kind = k;
  if (k === 'place' && h.radius == null) h.radius = 5;
  if (k === 'quest' && !h.questStatus.length) h.questStatus = ['Started'];
}

/* ── 地图 ── */
/* 页面上的地图小方块：常用的、名单里其余的（rest）、这条提示写了但名单里没有的（known:false，照样显示，不许悄悄丢） */
export function mapList(known, mine){
  const all = [...COMMON, ...(known || []).filter(m => !has(COMMON, m))];
  return [...all.map(id => ({id, known:true, rest:!has(COMMON, id)})), ...(mine || []).filter(m => !has(all, m)).map(id => ({id, known:false, rest:false}))];
}
/* 勾着的图照名单的顺序写（勾掉再勾上还是同一行），名单里有的用名单的大小写 */
export const orderMaps = (known, ids) => mapList(known, ids).map(m => m.id).filter(id => has(ids, id));
export const toggleMap = (h, known, id) => { h.maps = orderMaps(known, has(h.maps, id) ? h.maps.filter(m => !same(m, id)) : [...h.maps, id]); };
export const allS3 = maps => S3.every(m => has(maps, m));
export const anyS3 = maps => S3.some(m => has(maps, m));

/* ── 任务状态 ── */
export const toggleSt = (list, all, s) => all.filter(x => (x === s) !== list.includes(x));

/* ── 把文件里的词认回来 ── */
/* 任务：id 相等，或者「名字当词写的样子」相等而且不重名；认不出 = null（页面红字、原词留着） */
export const findQuest = (quests, word) => !word ? null
  : (quests || []).find(q => same(q.id, word)) || (quests || []).find(q => q.key && q.key === word && !q.dup) || null;
export const questName = q => q ? q.title || q.name || q.id : '';
/* 目标 id 在哪条任务里 */
export const ownerOf = (quests, cond) => !cond ? null : (quests || []).find(q => (q.conds || []).some(c => same(c.id, cond))) || null;
export const condOf = (q, cond) => (q?.conds || []).find(c => same(c.id, cond)) || null;
/* 商人：剧本名（24 位 id）相等，或者只有一份剧本叫这个名字 */
export function findTrader(traders, word){
  if (!word) return null;
  const byName = (traders || []).filter(x => same(x.name, word));
  return (traders || []).find(x => same(x.script, word)) || (byName.length === 1 ? byName[0] : null);
}
/* 挑了商人往文件里写什么：名字只对应一份剧本（而且能当一个词写）就写名字，否则写剧本名 */
export const traderWord = (traders, x) => x.name && !/[\s"()]/.test(x.name) && traders.filter(y => same(y.name, x.name)).length === 1 ? x.name : x.script;

/* ── 必填 ── */
/* 这条提示还差哪几格（存之前拦）：标题；进图 / 走到某处的地图；走到某处的坐标和多近；任务状态的任务和状态；目标；商人和节点 */
export function missing(h){
  const m = [], k = h.kind;
  if (!String(h.title || '').trim()) m.push('title');
  if (isRaid(k) && !(h.maps || []).length) m.push('maps');
  if (k === 'place' && [h.x, h.y, h.z].some(v => v == null)) m.push('xyz');
  if (k === 'place' && !(h.radius > 0)) m.push('radius');
  if (k === 'quest' && !h.quest) m.push('quest');
  if (k === 'quest' && !(h.questStatus || []).length) m.push('qstatus');
  if (k === 'done' && !h.condition) m.push('cond');
  if (k === 'talk' && !h.trader) m.push('trader');
  if (k === 'talk' && !h.node) m.push('node');
  return m;
}

/* ── 语言 ── */
export const trOf = (h, l) => Object.entries(h.tr || {}).find(([k]) => same(k, l))?.[1] || null;
/* 这条提示写了字的语言（ch 永远有；别的要有标题才算，同编译器 AddTexts） */
export const langsOf = h => ['ch', ...Object.keys(h.tr || {}).filter(l => !same(l, 'ch') && String(h.tr[l]?.title || '').trim()).map(lc)];
/* 这门语言的玩家在游戏里看到什么：游戏语言 → 英文 → 中文，标题和正文各退各的（服务端一格一格补）。
   → {title, text, tl, xl}：tl / xl 是标题 / 正文实际用的那门语言 */
export function shownTo(h, lang){
  const pick = f => {
    for (const l of same(lang, 'ch') ? [] : [lang, 'en']){ const v = String(trOf(h, l)?.[f] || '').trim(); if (v) return [v, lc(l)]; }
    return [String(h[f] || ''), 'ch'];
  };
  const [title, tl] = pick('title'), [text, xl] = String(h.text || '').trim() ? pick('text') : ['', tl];
  return {title, text, tl, xl};
}
/* 换一行译文的语言：键换掉、顺序不动 */
export const renameTr = (h, from, to) => { h.tr = Object.fromEntries(Object.entries(h.tr).map(([k, v]) => [k === from ? to : k, v])); };
