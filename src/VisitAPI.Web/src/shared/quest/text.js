import { Q, touch } from './store.svelte.js';
import { qt, qhas } from './copy.js';
import { ui } from '../../lib/prefs.svelte.js';
import { itemById } from '../items/items.svelte.js';

export const zhUI = () => ui.lang === 'zh';
export const dig = (o, p) => p.split('.').reduce((x, k) => x == null ? x : x[k], o);
export function put(o, p, v){ const k = p.split('.'), last = k.pop(); for (const x of k) o = (o[x] ??= {}); o[last] = v; }
export function del(o, p){ const k = p.split('.'), last = k.pop(); for (const x of k){ o = o[x]; if (o == null) return; } delete o[last]; }
export const NEWID = () => Array.from({length:24}, () => '0123456789abcdef'[Math.random() * 16 | 0]).join('');
export const isMongoId = s => /^[0-9a-fA-F]{24}$/.test(String(s ?? ''));
const num = n => Number(n || 0).toLocaleString(zhUI() ? 'zh-CN' : 'en-US');
export const ROMAN = ['—', 'Ⅰ', 'Ⅱ', 'Ⅲ', 'Ⅳ'];
export const issueText = e => qt('qe_' + e.code, ...(e.args || []));

export const qlangs = () => ['ch', 'en', ...Object.keys(Q.db?.locales || {}).filter(k => k !== 'ch' && k !== 'en').sort()];
export const qlangLabel = l => l === 'ch' ? '中文' : l.toUpperCase();
const invKey = q => `${q?._id} whileAvailableMessageText`;
export const qtext = (q, f) => qloc(f === '__invite' ? invKey(q) : q?.[f]);
export function qsetText(q, f, v){
  if (f === '__invite'){ (Q.db.locales[Q.lang] ??= {})[invKey(q)] = v; if (q.mailSettings) q.mailSettings.whileAvailableMessageText ??= invKey(q); return; }
  if (!q[f]) q[f] = `${q._id} ${f}`;
  (Q.db.locales[Q.lang] ??= {})[q[f]] = v;
}
export const qloc = k => (Q.db.locales[Q.lang] || {})[k] ?? '';
const qsetLoc = (k, v) => { (Q.db.locales[Q.lang] ??= {})[k] = v; };
const followers = new Map();
export const qsetLocSync = (k, v) => { const was = qloc(k); qsetLoc(k, v);
  const from = followers.get(k) ?? new Map(); from.delete(Q.lang);
  for (const l of Object.keys(Q.db.locales)) if (l !== Q.lang){ const L = (Q.db.locales[l] ??= {});
    if (!Object.hasOwn(L, k) || (from.get(l) === Q.lang && L[k] === was)){ L[k] = v; from.set(l, Q.lang); } }
  followers.set(k, from); };

export const qname = q => qtext(q, 'name') || q?.QuestName || q?._id || '';
export const setQuestName = (q, v) => { qsetText(q, 'name', v); q.QuestName = v; touch(); };
export const qtrader = id => (Q.db?.traders || []).find(t => t.id === id)?.[zhUI() ? 'zh' : 'en'] || qt('q_unknown_trader', String(id || '').slice(0, 8));
export const qmap = id => (Q.db?.maps || []).find(m => m.id === (id || 'any'))?.[zhUI() ? 'zh' : 'en'] || qt('q_unknown_map', String(id || '').slice(0, 8));
const mapShort = s => { const e = (Q.db?.exits || []).find(x => x.map.toLowerCase() === String(s || '').toLowerCase()); return e ? qmap(e.id) : String(s || ''); };
const exitName = n => { for (const e of Q.db?.exits || []){ const x = e.exits.find(t => t.name === n); if (x) return zhUI() ? x.zh : x.en; } return String(n || ''); };
export const exitKind = x => { const s = x.status || []; return s.includes('Survived') ? 'survive' : s.length && s.every(v => v === 'Transit') ? 'transit' : 'end'; };
const exitStates = x => (x.status || []).map(v => qt('q_es_' + v)).join(' / ');
export const areaName = t => { const a = (Q.db?.areas || []).find(a => a.type === +t); return a ? (zhUI() ? a.zh : a.en) : qt('q_unknown_area', String(t)); };
export const effectiveZone = o => o.zoneId || (Q.db?.visitApiDb && Array.isArray(o.zoneIds) ? o.zoneIds.find(s => typeof s === 'string' && s.length) : '') || '';
export const hoursOf = s => Number(s) / 3600;

export const itemKind = s => /^(craft|offer):/.test(String(s ?? '')) ? String(s).slice(0, 5) : 'item';
export const itemTpl = s => String(s ?? '').replace(/^(craft|offer):/, '');
export const itemLabel = (id, zh = Q.lang === 'ch') => { const tpl = itemTpl(id), it = itemById(tpl); return it ? (zh ? it.zh : it.en) : tpl.slice(0, 10) + '…'; };
export const botGroups = () => Q.db?.botGroups || [];
const botGroupName = r => {
  const s = Array.isArray(r) ? r : [], hit = botGroups().filter(g => g.roles.every(x => s.includes(x)));
  return hit.length && hit.reduce((n, g) => n + g.roles.length, 0) === s.length ? hit.map(g => g.name).join(' / ') : '';
};

export const QSTATUS = [['done', [4]], ['taken', [2, 4]], ['started', [2]], ['doneorfail', [4, 5]]];
const qstName = st => (st || []).map(n => qhas('q_st_' + n) ? qt('q_st_' + n) : String(n)).join(' / ');
export function objText(c){
  const inner = c.conditionType === 'CounterCreator' ? (c.counter?.conditions || []) : [c];
  const at = inner.find(x => x.conditionType === 'Location');
  const val = x => c.value ?? x.value ?? 1;
  const atMaps = () => at ? qt('q_c_at', (at.target || []).map(mapShort).join(' / ')) : '';
  const one = x => ({
    VisitPlace:() => qt('q_c_VisitPlace', x.target),
    LeaveItemAtLocation:() => qt('q_c_placement', val(x), effectiveZone(x)),
    PlaceBeacon:() => qt('q_c_beacon', effectiveZone(x)),
    Kills:() => qt('q_c_Kills', val(x), botGroupName(x.savageRole) || (x.target === 'Savage' ? qt('q_c_savage') : (x.target || qt('q_c_target')))) + atMaps(),
    ExitStatus:() => (exitKind(x) === 'survive' ? qt('q_c_ExitStatus', val(x)) : exitKind(x) === 'transit' ? qt('q_c_Transit', val(x)) : qt('q_c_ExitEnd', val(x), exitStates(x)))
      + atMaps() + (inner.some(y => y.conditionType === 'ExitName') ? qt('q_c_exit', exitName(inner.find(y => y.conditionType === 'ExitName').exitName)) : ''),
    ExitName:() => null,
    TransitionLocation:() => qt('q_c_TransitionLocation', val(x), (x.target || []).map(t => String(t).toLowerCase() === 'any' ? qt('q_map_any') : mapShort(t)).join(' / ')),
    HandoverItem:() => qt('q_c_HandoverItem', val(x), (x.target || []).length),
    FindItem:() => qt('q_c_FindItem', val(x), (x.target || []).length),
    Skill:() => qt('q_c_Skill', x.target, val(x)),
    HideoutArea:() => qt('q_c_HideoutArea', areaName(x.areaType), x.compareMethod || '>=', val(x)),
    Quest:() => qt((x.status || []).join() === '4' || !(x.status || []).length ? 'q_c_Quest' : 'q_c_Quest_st', Q.db.quests[x.target] ? qname(Q.db.quests[x.target]) : x.target, qstName(x.status))
      + (+x.availableAfter > 0 ? qt('q_c_wait', hoursOf(x.availableAfter)) : ''),
    Level:() => qt('q_c_Level', x.compareMethod || '≥', val(x)),
    TraderStanding:() => qt('q_c_TraderStanding', qtrader(x.target), x.compareMethod || '≥', val(x)),
    TraderLoyalty:() => qt('q_c_TraderLoyalty', qtrader(x.target), val(x)),
    Location:() => null,
  }[x.conditionType] || (() => qt('q_c_unknown', x.conditionType)))();
  const parts = inner.map(one).filter(Boolean);
  return {kind:inner.map(x => x.conditionType).filter(k => k !== 'Location' && k !== 'ExitName')[0] || c.conditionType,
    text:parts.join(' · ') || c.conditionType, value:c.value ?? 1};
}
export const isHideout = c => c.conditionType === 'HideoutArea';
export const hideoutTitle = c => { const a = (Q.db?.areas || []).find(x => x.type === +c.areaType), nm = a ? (Q.lang === 'ch' ? a.zh : a.en) : String(c.areaType ?? '');
  return Q.lang === 'ch' ? `${nm} 等级 ${c.value ?? 1}` : `${nm} level ${c.value ?? 1}`; };

export const CURRENCY = {'5449016a4bdc2d6f028b456f':{code:'RUB', key:'q_r_rub'}, '5696686a4bdc2da3298b456a':{code:'USD', key:'q_r_usd'},
  '569668774bdc2da2298b4568':{code:'EUR', key:'q_r_eur'}};
export function rewText(r){
  if (r.type === 'Experience') return {tag:'EXP', label:qt('q_r_Experience'), v:(+r.value >= 0 ? '+' : '') + num(r.value)};
  if (r.type === 'Item'){
    const it = (r.items || [])[0], cur = it && CURRENCY[it._tpl]?.key;
    if (cur) return {tag:'₽', label:qt(cur), v:'(' + num(r.value) + ')', cur};
    const nm = it && itemById(it._tpl);
    return {tag:'※', label:nm ? (Q.lang === 'ch' ? nm.zh : nm.en) : qt('q_r_Item'), v:'×' + (r.value || 1)};
  }
  if (r.type === 'TraderStanding') return {tag:'↗', label:qtrader(r.target), v:(+r.value > 0 ? '+' : '') + r.value};
  if (r.type === 'TraderUnlock') return {tag:'↗', label:qt('q_r_TraderUnlock'), v:qtrader(r.target)};
  return {tag:'?', label:r.type || qt('q_r_unknown'), v:r.value ?? ''};
}

export const condKeys = conds => conds.flatMap(c => [c.id, c.id && c.id + ' desc', c.id && c.id + '_hint', c.id && c.id + ' talk', c.questNoteId,
  ...(c.counter?.conditions || []).map(x => x.id)]).filter(Boolean);
export const allConds = q => ['AvailableForStart', 'AvailableForFinish', 'Fail'].flatMap(g => q.conditions?.[g] || []);
export const dropLoc = keys => {
  const used = new Set(Object.values(Q.db.quests).flatMap(q => [...Object.values(q).filter(x => typeof x === 'string'), ...Object.values(q.notes || {}), ...condKeys(allConds(q))]));
  for (const L of Object.values(Q.db.locales)) for (const k of keys) if (!used.has(k)) delete L[k];
};
export const clearLoc = keys => { for (const k of keys){ const v = qloc(k);
  for (const L of Object.values(Q.db.locales)) if (Object.hasOwn(L, k) && (L[k] === v || !String(L[k] ?? '').trim())) delete L[k]; } };
export const locHasText = k => Object.values(Q.db.locales).some(L => String(L[k] ?? '').trim());
export const dropNoteLinks = (q, id) => { const nl = dig(q, 'visitapi.noteLinks'); if (!nl) return; delete nl[id]; if (!Object.keys(nl).length) del(q, 'visitapi.noteLinks'); };
export function unlinkCondition(q, id){
  for (const c of allConds(q)){
    if (c.parentId === id) c.parentId = '';
    if (Array.isArray(c.visibilityConditions)) c.visibilityConditions = c.visibilityConditions.filter(x => x.target !== id);
  }
  if (Array.isArray(q.visitapi?.anyOf)){ q.visitapi.anyOf = q.visitapi.anyOf.filter(x => x !== id); if (!q.visitapi.anyOf.length) delete q.visitapi.anyOf; }
}
export function setNoteText(q, k, text){
  if (!q.notes?.[k] && !text.trim()) return;
  q.notes ??= {}; q.notes[k] ??= NEWID();
  if (text.trim()) qsetLocSync(q.notes[k], text);
  else { const id = q.notes[k]; clearLoc([id]);
    if (!locHasText(id)){ delete q.notes[k]; if (!Object.keys(q.notes).length) delete q.notes; dropNoteLinks(q, id); } }
  touch();
}
export const descText = c => c.id ? (qloc(c.id + '_hint') || qloc(c.id + ' desc')) : '';
export const descKey = c => Object.values(Q.db.locales).some(L => Object.hasOwn(L, c.id + '_hint')) ? c.id + '_hint'
  : Object.values(Q.db.locales).some(L => Object.hasOwn(L, c.id + ' desc')) ? c.id + ' desc' : c.id + '_hint';

export const gates = q => (q.conditions?.AvailableForStart || []).filter(c => c.conditionType !== 'TraderLoyalty');
export const loyaltyOf = q => { const c = (q.conditions?.AvailableForStart || []).find(x => x.conditionType === 'TraderLoyalty'); return c ? +c.value || 1 : 0; };
export function setLoyalty(q, n){
  q.conditions ??= {AvailableForStart:[], AvailableForFinish:[], Fail:[]};
  const L = (q.conditions.AvailableForStart ??= []), i = L.findIndex(x => x.conditionType === 'TraderLoyalty');
  if (!n){ if (i >= 0) L.splice(i, 1); return; }
  if (i >= 0){ Object.assign(L[i], {target:q.traderId, value:n}); return; }
  L.unshift({conditionType:'TraderLoyalty', id:NEWID(), target:q.traderId, value:n, compareMethod:'>=', dynamicLocale:false, visibilityConditions:[]});
}

export const grpOf = q => Array.isArray(q?.visitapi?.anyOf) ? q.visitapi.anyOf : null;
export const inGrp = (q, c) => q?.visitapi?.anyOf === true || !!(c.id && grpOf(q)?.includes(c.id));
export const anyOfOn = v => Array.isArray(v) ? v.length > 0 : v != null && v !== false;
export const isOpt = c => !!c.parentId || c.isNecessary === false;
export const optTop = c => c.isNecessary === false && !c.parentId;
export const visOf = c => (c.visibilityConditions || []).map(v => v.target).filter(Boolean);
export const visSet = (c, target) => {
  const all = c.visibilityConditions || [], first = visOf(c)[0], rest = all.filter(v => v.target !== first), keep = all.find(v => v.target === first);
  c.visibilityConditions = target ? [keep ? {...keep, target} : {conditionType:'CompleteCondition', id:NEWID(), target}, ...rest] : rest;
};
export const condLabel = (q, id) => { const c = (q?.conditions?.AvailableForFinish || []).find(x => x.id === id);
  return c ? (isHideout(c) ? hideoutTitle(c) : (c.id && qloc(c.id)) || objText(c).text) : String(id || '').slice(0, 8) + '…'; };
export function objRowView(q, c){
  const o = objText(c), a = visOf(c)[0], L = Q.db.locales[Q.lang] || {};
  return {o, hd:isHideout(c), title:hideoutTitle(c), txt:c.id && Object.hasOwn(L, c.id) ? L[c.id] : o.text, opt:isOpt(c), top:optTop(c),
    desc:descText(c), after:a ? visAfter(q, a) : ''};
}
export function grpLive(q){
  const g = grpOf(q)?.filter(x => typeof x === 'string'), ids = (q?.conditions?.AvailableForFinish || []).map(c => c?.id);
  return g && g.length >= 2 && g.every(x => ids.includes(x)) ? g : null;
}
function visAfter(q, a){
  const g = grpLive(q);
  if (g && a === g[0]) return qt('q_vis_after_grp');
  return qt('q_vis_after', condLabel(q, a)) + (g?.includes(a) ? qt('q_vis_after_mem') : '');
}
export const setObjText = (c, v) => { qsetLocSync(c.id, v); touch(); };

export const TSRC = t => t.source === 'mod' ? qt('q_src_mod', t.from) : t.source === 'dlg' ? qt('q_src_dlg') : t.source === 'used' ? qt('q_src_used') : qt('q_src_spt');
export const isRealTrader = t => t.source === 'spt' || t.source === 'mod';
export const traderFound = id => { const t = (Q.db?.traders || []).find(x => x.id === id); return (t && isRealTrader(t)) || (Q.db?.knownTraders || []).includes(id); };
export const traderLabel = t => (zhUI() ? t.zh : t.en) + (t.source === 'mod' ? ' · ' + t.from : '');
export const traderItems = (all = Q.db?.traders || []) => all.map(t => ({a:t.id, n:traderLabel(t)}));
