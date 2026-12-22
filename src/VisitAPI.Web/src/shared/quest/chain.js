import { Q, touch } from './store.svelte.js';
import { qt, QCOPY } from './copy.js';
import { dig, put, del, NEWID, qname } from './text.js';

export const isChap = q => dig(q, 'visitapi.chapter') === true;
export const subConds = q => (q?.conditions?.AvailableForFinish || []).filter(c => c.conditionType === 'Quest');
export const chaptersOf = id => Object.keys(Q.db.quests).filter(c => isChap(Q.db.quests[c]) && subConds(Q.db.quests[c]).some(x => x.target === id));
const CH_OFFICIAL = {'68cbd33676fe74b1e80bfd91':1, '68cbcdc4c964ab83cc0c928e':2, '68da33fe00868edcb6025ac4':3, '68da36cf7cff54fc6109874a':4,
  '6900927ab7d28358f80b9421':5, '68e784b7fa3f1fa3770094ba':5.5, '6903d779fdfc4078740a4bd0':6, '69052e18e680c2d3e3034d3a':7,
  '68e3a35002661eb2d30ce387':8, '69d38381cea4b428690ea1d9':9};
export const chFixed = x => CH_OFFICIAL[String(x || '').toLowerCase()];
const chOrd = x => { if (chFixed(x) != null) return chFixed(x); const o = dig(Q.db.quests[x], 'visitapi.order'); return typeof o === 'number' ? o : 100; };
export const chapters = () => (Q.rev, Q.db?.ok ? Object.keys(Q.db.quests).filter(x => isChap(Q.db.quests[x])).sort((a, b) => chOrd(a) - chOrd(b)) : []);
export const chapItems = q => [...new Set(dig(q, 'visitapi.items') || [])];

export const qafterL = q => { const v = dig(q, 'visitapi.startAfter'); return (Array.isArray(v) ? v : [v]).filter(t => typeof t === 'string' && t); };
export const qafter = q => qafterL(q)[0] || '';
const qafters = id => qafterL(Q.db.quests[id] || {});
export const qafterName = q => { const L = qafterL(q).map(t => Q.db.quests[t] ? qname(Q.db.quests[t]) : t.slice(0, 8) + '…'); return L.join(' / ') + (L.length > 1 ? qt('q_after_any') : ''); };
function qprereq(id){
  const out = [];
  for (const c of (Q.db.quests[id]?.conditions?.AvailableForStart || [])){
    const inner = c.conditionType === 'CounterCreator' ? (c.counter?.conditions || []) : [c];
    for (const x of inner) if (x.conditionType === 'Quest' && x.target) out.push(x.target);
  }
  return out;
}
export const qedgesUp = id => [...new Set([...qprereq(id), ...qafters(id)])];
export function chainUp(id, up = qprereq){
  const seen = new Set(), walk = x => up(x).forEach(p => { if (Q.db.quests[p] && !seen.has(p)){ seen.add(p); walk(p); } });
  walk(id); return seen;
}
export function chainOf(id){
  const up = new Set(), down = new Set(), ids = Object.keys(Q.db.quests);
  const walkUp = x => qedgesUp(x).forEach(p => { if (Q.db.quests[p] && !up.has(p)){ up.add(p); walkUp(p); } });
  const walkDown = x => ids.filter(k => qedgesUp(k).includes(x)).forEach(c => { if (!down.has(c)){ down.add(c); walkDown(c); } });
  walkUp(id); walkDown(id);
  return new Set([id, ...up, ...down]);
}
export function depths(ids = Object.keys(Q.db.quests), up = id => qedgesUp(id).filter(x => Q.db.quests[x])){
  const depth = {};
  const d = id => {
    if (depth[id] !== undefined) return depth[id];
    depth[id] = 0;
    const p = up(id);
    return depth[id] = p.length ? Math.max(...p.map(d)) + 1 : 0;
  };
  ids.forEach(d);
  return depth;
}

export const qtimed = q => (q?.conditions?.AvailableForStart || []).find(c => c.conditionType === 'Quest' && +c.availableAfter > 0) || null;
export const qtimedName = q => { const t = qtimed(q)?.target, s = Q.db.quests[t]; return s ? qname(s) : String(t || '').slice(0, 8) + '…'; };
export const condBase = () => ({id:NEWID(), dynamicLocale:false, visibilityConditions:[], index:0});
export function setWhen(s, mode, target, hours){
  const auto = dig(s, 'visitapi.autoStart') === true;
  del(s, 'visitapi.autoStart'); del(s, 'visitapi.startAfter');
  if (mode === 'auto') put(s, 'visitapi.autoStart', true);
  else if (mode === 'after' && target) put(s, 'visitapi.startAfter', target);
  else if (mode === 'timed' && target){
    const L = ((s.conditions ??= {}).AvailableForStart ??= []);
    const c = L.find(x => x.conditionType === 'Quest' && x.target === target) || L[L.push({conditionType:'Quest', ...condBase(), target, status:[4], availableAfter:0}) - 1];
    c.availableAfter = Math.round(hours * 3600); if (auto) put(s, 'visitapi.autoStart', true);
  }
}
export const qsibs = (s, ch) => new Set(ch ? subConds(ch).map(c => c.target).filter(t => t !== s._id) : []);
export const qtimedIn = (s, ch) => { const sb = qsibs(s, ch);
  return (s?.conditions?.AvailableForStart || []).find(c => c.conditionType === 'Quest' && +c.availableAfter > 0 && sb.has(c.target)) || null; };
export const failOk = c => (c.status || []).some(x => x === 5 || x === 6);
export function normFin(q){ (q.conditions?.AvailableForFinish || []).forEach((c, i) => { c.index = i; }); }
export const subPick = q => Object.keys(Q.db.quests).filter(x => x !== q._id && !isChap(Q.db.quests[x]) && !subConds(q).some(c => c.target === x))
  .map(x => ({a:x, n:qname(Q.db.quests[x])}));
export function subLoc(c){
  const s = Q.db.quests[c.target];
  for (const L of ['ch', 'en']){
    const nm = (Q.db.locales[L] || {})[s?.name] || s?.QuestName || c.target;
    (Q.db.locales[L] ??= {})[c.id] = L === 'ch' ? `完成「${nm}」` : `Complete “${nm}”`;
  }
}
export function addSub(target, q){
  const s = Q.db.quests[target];
  if (!s || target === q._id || isChap(s)) return false;
  const c = {conditionType:'Quest', id:NEWID(), index:0, dynamicLocale:false, visibilityConditions:[], parentId:'', globalQuestCounterId:'', target, status:[4], availableAfter:0, isFinisher:false};
  ((q.conditions ??= {}).AvailableForFinish ??= []).push(c); subLoc(c); normFin(q);
  if (dig(q, 'visitapi.mailRewardsOnly') === true) for (const L of ['ch', 'en']){ const k = `${target} successMessageText`, v = (Q.db.locales[L] || {})[k];
    if (v === QCOPY.zh.q_new_mail || v === QCOPY.en.q_new_mail) Q.db.locales[L][k] = ''; }
  touch();
  return true;
}
/* 「终章」（isFinisher）= 这条一完成，整章当场收尾、没做的目标在游戏里显示成失败（收章是游戏自己做的）。整章只标了一条、又正好是最后一条 =
   一条线走到底的章节：加、删、换顺序之后，终章跟着最后一条走。一条没标、标了几条（多结局）、故意标在中间的都不动 */
export const oneEnd = q => { const s = subConds(q), f = s.filter(x => x.isFinisher); return f.length === 1 && s.at(-1) === f[0] ? f[0] : null; };
export function keepEnd(q, change){
  const end = isChap(q) ? oneEnd(q) : null, out = change(), last = subConds(q).at(-1);
  if (end && last && last !== end){ end.isFinisher = false; last.isFinisher = true; touch(); }
  return out;
}
export function chainSubs(q){
  const subs = subConds(q); let n = 0;
  subs.forEach((c, i) => {
    if (!i) return; const t = Q.db.quests[c.target], p = subs[i - 1].target;
    if (!t || !Q.db.quests[p] || qafter(t) || dig(t, 'visitapi.autoStart') === true || (t.conditions?.AvailableForStart || []).some(x => x.conditionType === 'Quest') || chainUp(p, qedgesUp).has(c.target)) return;
    setWhen(t, 'after', p); n++;
  });
  touch(); return n;
}
export const makeChapter = q => { put(q, 'visitapi.chapter', true); touch(); };
const MAILB = {successMessageText:'Success', startedMessageText:'Started', failMessageText:'Fail'};
export const mailQuiet = (q, f) => !!MAILB[f] && [q._id, ...chaptersOf(q._id)].some(c => dig(Q.db.quests[c], 'visitapi.mailRewardsOnly') === true)
  && !(q.rewards?.[MAILB[f]] || []).some(r => r.type === 'Item');

export function addPrereq(src, target){
  if (src === target) return [qt('q_link_self'), false];
  const q = Q.db.quests[target];
  if (qprereq(target).includes(src)) return [qt('q_link_dup'), false];
  if (chainUp(src).has(target)) return [qt('q_link_cycle', qname(Q.db.quests[src]), qname(q)), false];
  if (chaptersOf(target).some(c => chaptersOf(src).includes(c))){
    if (qafter(q) === src) return [qt('q_link_dup'), false];
    if (qafter(q)) return [qt('q_link_has_after', qafterName(q)), false];
    if (chainUp(src, qedgesUp).has(target)) return [qt('q_link_cycle', qname(Q.db.quests[src]), qname(q)), false];
    setWhen(q, 'after', src); touch();
    return [qt('q_link_after', qname(Q.db.quests[src]), qname(q)) + ' · ' + qt('q_no50', qt('q_no50_after')), true];
  }
  ((q.conditions ??= {}).AvailableForStart ??= []).push({conditionType:'Quest', ...condBase(), target:src, status:[4], availableAfter:0});
  touch();
  return [qt('q_link_ok', qname(Q.db.quests[src]), qname(q)), true];
}
