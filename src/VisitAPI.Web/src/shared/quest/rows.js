import { Q, touch } from './store.svelte.js';
import { qt, qhas } from './copy.js';
import { itemsLoad } from '../items/items.svelte.js';
import { dig, put, del, NEWID, ROMAN, isMongoId, qloc, qsetLocSync, clearLoc, locHasText, dropLoc, dropNoteLinks, condKeys, descText, descKey,
  gates, loyaltyOf, setLoyalty, grpOf, isOpt, visOf, visSet, condLabel, exitKind, qname, qmap, qtrader, itemLabel, itemKind, itemTpl,
  isRealTrader, TSRC, traderItems, traderLabel, QSTATUS, unlinkCondition, hoursOf, zhUI } from './text.js';
import { chainUp, qedgesUp, chaptersOf, isChap, normFin, subConds, subPick, subLoc, addSub, keepEnd, failOk, qafter, qsibs, qtimedIn, setWhen } from './chain.js';
import { QTYPES, OBJ_KINDS, REW_KINDS, GATE_KINDS, advOf, itemLine, addObjective, addItemObjective, addGate, addFailCond, addReward,
  addFailRew, setTrader, newSub } from './edit.js';

const kindItems = ks => ks.map(k => ({a:k, n:qt('q_k_' + k), d:qhas('q_k_' + k + '_d') ? qt('q_k_' + k + '_d') : null}));
const done = ui => { ui.close(); touch(); };

export async function askDesc(ui, row){
  if (!row?.id) return;
  const v = await ui.ask(qt('q_ask_desc'), descText(row));
  if (v == null) return;
  if (v.trim()) qsetLocSync(descKey(row), v.trim()); else clearLoc([row.id + '_hint', row.id + ' desc']);
  touch();
}

export function necToggle(ui, q, i){
  const L = q.conditions.AvailableForFinish, c = L[i];
  if (isOpt(c)){ c.isNecessary = true; c.parentId = ''; touch(); return; }
  if (c.id && L.some(x => x.parentId === c.id)) return ui.say(qt('q_opt_haskids'));
  const cands = L.filter(x => x !== c && x.id && !x.parentId && x.isNecessary !== false);
  if (!c.id || !cands.length) return ui.say(qt('q_opt_noparent'));
  ui.menu(qt('q_m_parent'), cands.map(x => ({a:x.id, n:condLabel(q, x.id)})), null, v => { c.parentId = v; c.isNecessary = false; done(ui); });
}

export const mapMenu = (ui, q) => ui.menu(qt('q_m_map'), (Q.db.maps || []).map(m => ({a:m.id, n:zhUI() ? m.zh : m.en})), q.location || 'any', v => { q.location = v; done(ui); });
export const llMenu = (ui, q) => ui.menu(qt('q_m_ll'), [0, 1, 2, 3, 4].map(n => ({a:String(n), n:n ? qt('q_lv', ROMAN[n]) : qt('q_ll_no')})), String(loyaltyOf(q)),
  v => { setLoyalty(q, +v); done(ui); });
export const typeMenu = (ui, q) => ui.menu(qt('q_m_type'), QTYPES.map(t => ({a:t, n:t})), q.type || 'Completion', v => { q.type = v; done(ui); });
export const sideMenu = (ui, q) => ui.menu(qt('q_m_side'), [{a:'Pmc', n:'Pmc'}, {a:'Scav', n:'Scav'}], q.side || 'Pmc', v => { q.side = v; done(ui); });
export function traderMenu(ui, q){
  const all = Q.db.traders || [], real = all.filter(isRealTrader), fake = all.filter(t => !isRealTrader(t));
  const row = t => ({a:t.id, n:traderLabel(t), d:TSRC(t)});
  ui.menu(qt('q_m_trader'), [...real.map(row), ...(fake.length ? [{h:qt('q_src_warn'), warn:true}, ...fake.map(t => ({...row(t), risky:true}))] : []),
    {h:qt('q_m_trader_id')}, {a:'__id', n:qt('q_m_trader_id') + '…'}], q.traderId, async v => {
    if (v === '__id'){
      v = ((await ui.ask(qt('q_ask_trader'), q.traderId || '')) || '').trim();
      if (!v) return;
      if (!isMongoId(v)) return ui.say(qt('q_bad_id', v));
    }
    setTrader(q, v); ui.close();
  });
}
function traderListMenu(ui, q, key, title){
  const have = dig(q, key) || [], rest = (Q.db.traders || []).filter(t => !have.includes(t.id));
  if (!rest.length) return ui.toast(qt('q_unlock_none'));
  ui.menu(qt(title), traderItems(rest), null, v => { put(q, key, [...have, v]); done(ui); });
}

export function addMenu(ui, q, what){
  if (what === 'sub') return ui.menu(qt('q_m_sub'), [...subPick(q), {a:'__new', n:qt('q_m_newsub')}], null, v => {
    ui.close();
    if (v === '__new') newSub(q); else if (!keepEnd(q, () => addSub(v, q))) ui.toast(qt('q_sub_bad'), 'bad');
  });
  if (what === 'unlock') return traderListMenu(ui, q, 'visitapi.unlockDialogue', 'q_m_unlock');
  if (what === 'lock') return traderListMenu(ui, q, 'visitapi.lockTraders', 'q_m_lock');
  if (what === 'item' || what === 'startitem'){
    const key = what === 'item' ? 'items' : 'startOnItems';
    return ui.pick({title:qt('q_add_item'), one:it => { const L = ((q.visitapi ??= {})[key] ??= []); if (!L.includes(it.id)) L.push(it.id); touch(); }});
  }
  const menus = {
    obj:['q_m_obj', kindItems(OBJ_KINDS), k => {
      if (k !== 'HandoverItem' && k !== 'FindItem') return addObjective(k, q);
      ui.pick({one:it => addItemObjective(k, q, [it.id], it), whole:(list, nm) => addItemObjective(k, q, list.map(x => x.id), nm)});
    }],
    rew:['q_m_rew', kindItems(REW_KINDS), k => rewAdd(ui, q, k, 'Success')],
    equip:['q_m_equip', kindItems(['Money', 'Item']), k => rewAdd(ui, q, k, 'Started')],
    gate:['q_m_gate', kindItems(GATE_KINDS), k => addGate(k, q)],
    failc:['q_m_failc', [{a:'Quest', n:qt('q_k_QuestDone')}, {a:'InRaid', n:qt('q_k_InRaid')}], k => addFailCond(k, q)],
    failr:['q_m_failr', [{a:'TraderStanding', n:qt('q_k_MinusStanding')}, {a:'Experience', n:qt('q_k_MinusExp')}], k => addFailRew(k, q)],
  }[what];
  if (!menus) return;
  const [title, items, run] = menus;
  ui.menu(qt(title), items, null, k => { ui.close(); keepEnd(q, () => run(k)); });
}
const rewAdd = (ui, q, k, grp) => k === 'Item' ? ui.pick({one:it => addReward('Item', grp, q, it.id)}) : addReward(k, grp, q);

export function rowMenu(ui, q, kind, i, grp){
  const L = {gate:() => gates(q), obj:() => q.conditions.AvailableForFinish, failc:() => q.conditions.Fail, rew:() => q.rewards[grp],
    item:() => (q.visitapi || {}).items || [], unlock:() => (q.visitapi || {}).unlockDialogue || [],
    startitem:() => (q.visitapi || {}).startOnItems || [], lock:() => (q.visitapi || {}).lockTraders || []}[kind]();
  if (kind === 'item' || kind === 'unlock' || kind === 'startitem' || kind === 'lock') return listRowMenu(ui, q, kind, i, L);
  const row = L[i], inner = row.conditionType === 'CounterCreator' ? (row.counter?.conditions || [])[0] : row;
  const it = kind === 'rew' ? rewItems(q, row, grp) : condItems(q, kind, i, row, inner);
  it.push({a:'del', n:qt('q_a_del')});
  ui.menu(qt('q_m_row'), it, null, a => rowAct(ui, q, kind, i, L, row, inner, a));
}
const LIST_KEY = {unlock:'visitapi.unlockDialogue', startitem:'visitapi.startOnItems', lock:'visitapi.lockTraders'};
function listRowMenu(ui, q, kind, i, L){
  if (kind !== 'item')
    return ui.menu(qt('q_m_row'), [{a:'del', n:qt('q_a_del')}], null, () => { L.splice(i, 1); if (!L.length) del(q, LIST_KEY[kind]); done(ui); });
  const row = L[i];
  return ui.menu(qt('q_m_row'), [...['item', 'craft', 'offer'].map(k => ({a:k, n:qt('q_a_it_' + k)})), {a:'del', n:qt('q_a_del')}], itemKind(row), a => {
    if (a === 'del'){ L.splice(i, 1); if (!L.length) del(q, 'visitapi.items'); }
    else L[i] = (a === 'item' ? '' : a + ':') + itemTpl(row);
    done(ui);
  });
}
function rewItems(q, row, grp){
  const it = [];
  if (row.type === 'Item') it.push({a:'item', n:qt('q_a_item')});
  it.push({a:'val', n:qt('q_a_val')});
  if (row.type === 'Experience' && grp === 'Success' && chaptersOf(q._id).length) it.push({a:'imp', n:qt(row.isImportant === true ? 'q_a_imp_off' : 'q_a_imp_on')});
  return it;
}
function condItems(q, kind, i, row, inner){
  const it = [], ct = inner?.conditionType;
  if (ct === 'HandoverItem' || ct === 'FindItem'){
    it.push({a:'item', n:qt('q_a_item')}, {a:'item_add', n:qt('q_a_item_add')});
    if ((inner.target || []).length > 1) it.push({a:'item_rm', n:qt('q_a_item_rm')});
  }
  if (ct === 'Quest') it.push({a:'quest', n:qt('q_a_quest')});
  const isArea = ct === 'HideoutArea';
  if (isArea) it.push({a:'area', n:qt('q_a_area')});
  const counted = !!row.counter?.conditions;
  if ((ct === 'Kills' || ct === 'ExitStatus') && counted) it.push({a:'map', n:qt('q_a_map')});
  if (ct === 'ExitStatus' && exitKind(inner) !== 'end'){ const sv = (inner.status || []).includes('Survived');
    it.push({a:'transit', n:qt(sv ? 'q_a_transit_on' : 'q_a_transit_off')});
    if (sv) it.push({a:'runner', n:qt((inner.status || []).includes('Runner') ? 'q_a_runner_off' : 'q_a_runner_on')});
    if (counted) it.push({a:'exit', n:qt('q_a_exit')}); }
  if (ct === 'TransitionLocation') it.push({a:'dest', n:qt('q_a_dest')});
  if (kind === 'gate' && ct === 'Quest') it.push({a:'wait', n:qt('q_a_wait')});
  if (kind === 'obj' && ct === 'Quest') it.push({a:'qstatus', n:qt('q_a_qstatus')});
  it.push({a:'num', n:qt(isArea ? 'q_a_lvl' : 'q_a_num')});
  if (advOf(row, inner).length) it.push({a:'adv', n:qt('q_a_adv')});
  if (kind === 'obj') it.push({a:'vis', n:qt('q_a_vis')}, {a:'desc', n:qt('q_a_desc')}, ...(row.id ? [{a:'talk', n:qt('q_a_talk')}] : []), {a:'cnote', n:qt('q_a_cnote')},
    {a:'counter', n:qt(row.showCounter === false ? 'q_a_counter_on' : 'q_a_counter_off')},
    ...(row.id ? [{a:'grp', n:qt(grpOf(q)?.includes(row.id) ? 'q_a_grp_out' : 'q_a_grp_in')}] : []));
  if (kind === 'obj' && i > 0) it.push({a:'up', n:qt('q_a_up')});
  return it;
}

const PICK_ACTS = ['quest', 'vis', 'grp', 'map', 'runner', 'transit', 'dest', 'qstatus', 'exit', 'area', 'adv'];
const FIELD_ACTS = ['wait', 'desc', 'talk', 'cnote', 'counter', 'imp', 'num', 'val'];
async function rowAct(ui, q, kind, i, L, row, inner, a){
  if (a === 'item' || a === 'item_add' || a === 'item_rm') return itemAct(ui, kind, row, inner, a);
  if (PICK_ACTS.includes(a)) return pickAct(ui, q, i, L, row, inner, a);
  ui.close();
  if (FIELD_ACTS.includes(a)) return fieldAct(ui, q, row, inner, a);
  keepEnd(q, () => moveOrDelete(q, kind, i, L, row, a));
}
function itemAct(ui, kind, row, inner, a){
  const tgSet = (ids, nm) => { inner.target = ids; if (nm && row.id) qsetLocSync(row.id, itemLine(inner.conditionType, nm)); touch(); };
  if (a === 'item'){ ui.close();
    if (kind === 'rew') return ui.pick({one:it => { const iid = row.items?.[0]?._id || NEWID();
      row.items = [{_id:iid, _tpl:it.id, upd:{StackObjectsCount:+row.value || 1}}]; row.target = iid; touch(); }});
    return ui.pick({one:it => tgSet([it.id], it), whole:(list, nm) => tgSet(list.map(x => x.id), nm)}); }
  if (a === 'item_add'){ ui.close(); const add = ids => tgSet([...new Set([...(Array.isArray(inner.target) ? inner.target : []), ...ids])]);
    return ui.pick({one:it => add([it.id]), whole:list => add(list.map(x => x.id))}); }
  return itemsLoad().then(() => ui.menu(qt('q_m_rm'), inner.target.map(id => ({a:id, n:itemLabel(id)})), null, id => { tgSet(inner.target.filter(x => x !== id)); ui.close(); }));
}
function setInner(row, type, fields){
  const C = row.counter.conditions, k = C.findIndex(x => x.conditionType === type);
  if (!fields){ if (k >= 0) C.splice(k, 1); }
  else if (k >= 0) Object.assign(C[k], fields);
  else C.push({conditionType:type, id:NEWID(), dynamicLocale:false, ...fields});
}
function pickAct(ui, q, i, L, row, inner, a){
  const ok = () => done(ui), map1 = c => c.counter?.conditions || [];
  if (a === 'quest'){ const sub = isChap(q) && L === q.conditions.AvailableForFinish;   /* 章节的目标 = 子任务：已经在这一章里的不列（同章节页的「换任务」） */
    return ui.menu(qt(sub ? 'q_m_sub' : 'q_m_prereq'), sub ? subPick(q) : Object.keys(Q.db.quests).filter(x => x !== q._id && !chainUp(x, qedgesUp).has(q._id)).map(x => ({a:x, n:qname(Q.db.quests[x])})),
      inner.target, v => { inner.target = v; if (sub){ subLoc(row); normFin(q); } ok(); }); }
  if (a === 'vis') return ui.menu(qt('q_m_vis'), [{a:'', n:qt('q_vis_none')}, ...L.map((x, j) => ({x, j})).filter(o => o.j !== i && o.x.id).map(o => ({a:o.x.id, n:condLabel(q, o.x.id)}))],
    visOf(row)[0] || '', v => { visSet(row, v); ok(); });
  if (a === 'grp'){ const g = grpOf(q) || [];
    if (g.includes(row.id)){ const r = g.filter(x => x !== row.id); if (r.length) q.visitapi.anyOf = r; else del(q, 'visitapi.anyOf'); }
    else (q.visitapi ??= {}).anyOf = [...g, row.id];
    return ok(); }
  const curMap = map1(row).find(x => x.conditionType === 'Location')?.target?.[0] || '';
  if (a === 'map') return ui.menu(qt('q_m_objmap'), [{a:'', n:qt('q_map_any')}, ...(Q.db.exits || []).map(e => ({a:e.map, n:qmap(e.id)}))], curMap, v => {
    setInner(row, 'Location', v ? {target:[v]} : null);
    const ex = map1(row).find(x => x.conditionType === 'ExitName');
    if (ex && v && !(Q.db.exits || []).find(e => e.map === v)?.exits.some(t => t.name === ex.exitName)) setInner(row, 'ExitName', null);
    ok(); });
  if (a === 'runner'){ const st = inner.status || []; inner.status = st.includes('Runner') ? st.filter(s => s !== 'Runner') : [...st, 'Runner']; return ok(); }
  if (a === 'transit'){ inner.status = (inner.status || []).includes('Survived') ? ['Transit'] : ['Survived', 'Transit']; return ok(); }
  if (a === 'dest') return ui.menu(qt('q_m_dest'), [{a:'any', n:qt('q_map_any')}, ...(Q.db.exits || []).map(e => ({a:e.map, n:qmap(e.id)}))],
    String((inner.target || [])[0] || 'any'), v => { inner.target = [v]; ok(); });
  if (a === 'qstatus') return ui.menu(qt('q_m_qstatus'), QSTATUS.map(([k]) => ({a:k, n:qt('q_qs_' + k)})), QSTATUS.find(([, st]) => st.join() === (inner.status || []).join())?.[0] || '',
    k => { inner.status = [...QSTATUS.find(([x]) => x === k)[1]]; ok(); });
  if (a === 'exit'){ const pool = (Q.db.exits || []).filter(e => !curMap || e.map === curMap);
    return ui.menu(qt('q_m_exit'), [{a:'', n:qt('q_exit_any')}, ...pool.flatMap(e => e.exits.map(t => ({a:t.name, n:(curMap ? '' : qmap(e.id) + ' · ') + (zhUI() ? t.zh : t.en)})))],
      map1(row).find(x => x.conditionType === 'ExitName')?.exitName || '', v => { setInner(row, 'ExitName', v ? {exitName:v} : null); ok(); }); }
  if (a === 'area') return ui.menu(qt('q_m_area'), (Q.db.areas || []).map(x => ({a:String(x.type), n:(zhUI() ? x.zh : x.en) + (x.max ? ' ≤' + x.max : '')})),
    String(inner.areaType), v => { inner.areaType = +v; ok(); });
  if (a === 'adv') return ui.adv(advOf(row, inner));
}
async function fieldAct(ui, q, row, inner, a){
  if (a === 'wait'){ const v = await ui.ask(qt('q_ask_wait'), +inner.availableAfter > 0 ? String(hoursOf(inner.availableAfter)) : '');
    if (v != null){ const h = Number(v); if (!Number.isFinite(h) || h < 0 || h * 3600 > 2147483647) return; inner.availableAfter = Math.round(h * 3600); touch(); } return; }
  if (a === 'desc') return askDesc(ui, row);
  if (a === 'talk'){ const v = await ui.ask(qt('q_ask_talk'), qloc(row.id + ' talk') || qt('q_talk_default', qtrader(q.traderId)));
    if (v != null){ if (v.trim()) qsetLocSync(row.id + ' talk', v.trim()); else clearLoc([row.id + ' talk']); touch(); } return; }
  if (a === 'cnote'){ const v = await ui.ask(qt('q_ask_cnote'), row.questNoteId ? qloc(row.questNoteId) : '');
    if (v != null){ if (v.trim()){ row.questNoteId ??= NEWID(); qsetLocSync(row.questNoteId, v.trim()); }
      else if (row.questNoteId){ const id = row.questNoteId; clearLoc([id]); if (!locHasText(id)){ delete row.questNoteId; dropNoteLinks(q, id); } }
      touch(); } return; }
  if (a === 'counter'){ if (row.showCounter === false) delete row.showCounter; else row.showCounter = false; return touch(); }
  if (a === 'imp'){ row.isImportant = row.isImportant !== true; return touch(); }
  if (a === 'num'){ const v = await ui.ask(qt(row.conditionType === 'HideoutArea' ? 'q_ask_lvl' : 'q_ask_num'), String(row.value ?? 1));
    if (v != null && v.trim() !== '' && Number.isFinite(Number(v))){ row.value = Number(v); touch(); } return; }
  if (a === 'val'){ const v = await ui.ask(qt('q_ask_val'), String(row.value ?? 1));
    if (v != null){ row.value = String(v);
      if (row.items?.[0]) (row.items[0].upd ??= {}).StackObjectsCount = +v || 1;
      touch(); } }
}
function moveOrDelete(q, kind, i, L, row, a){
  if (a === 'up' && i > 0) L.splice(i - 1, 0, L.splice(i, 1)[0]);
  if (a === 'del'){
    if (kind === 'gate') q.conditions.AvailableForStart.splice(q.conditions.AvailableForStart.indexOf(row), 1); else L.splice(i, 1);
    if (kind === 'obj' && row.id){
      ['AvailableForStart', 'AvailableForFinish', 'Fail'].forEach(g => (q.conditions?.[g] || []).forEach(x => {
        if (visOf(x).includes(row.id)) x.visibilityConditions = (x.visibilityConditions || []).filter(v => v.target !== row.id); }));
      L.forEach(x => { if (x.parentId === row.id) x.parentId = ''; });
      const gd = grpOf(q); if (gd){ const r = gd.filter(x => x !== row.id); if (r.length) q.visitapi.anyOf = r; else del(q, 'visitapi.anyOf'); }
    }
    if (kind !== 'rew') dropLoc(condKeys([row]));
  }
  if (kind === 'obj' && isChap(q)) normFin(q);
  touch();
}

export function whenMenu(ui, s, ch){
  const tm = qtimedIn(s, ch), sb = qsibs(s, ch);
  const cur = qafter(s) ? 'after' : dig(s, 'visitapi.autoStart') ? 'auto' : tm ? 'timed' : 'manual';
  const dropTimed = keep => { const L = s.conditions?.AvailableForStart || [];
    for (let i = L.length; i--;) if (L[i].conditionType === 'Quest' && +L[i].availableAfter > 0 && sb.has(L[i].target) && L[i].target !== keep) L.splice(i, 1); };
  ui.menu(qt('q_m_when'), [{a:'auto', n:qt('q_when_auto')}, {a:'after', n:qt('q_when_after') + ' · ' + qt('q_no50s'), d:qt('q_no50', qt('q_no50_after'))}, {a:'timed', n:qt('q_when_timed'), d:qt('q_when_timed_d')},
    {a:'manual', n:qt('q_when_manual')}], cur, a => {
    if (a === 'auto' || a === 'manual'){ ui.close(); dropTimed(); setWhen(s, a); return touch(); }
    const sibs = ch ? subConds(ch).map(c => c.target).filter(t => t !== s._id && Q.db.quests[t] && !chainUp(t, qedgesUp).has(s._id)) : [];
    if (!sibs.length){ ui.close(); return ui.toast(qt('q_after_alone')); }
    ui.menu(qt(a === 'timed' ? 'q_m_timed' : 'q_m_after'), sibs.map(t => ({a:t, n:qname(Q.db.quests[t])})), a === 'timed' ? tm?.target : qafter(s), async v => {
      ui.close();
      if (a === 'after'){ dropTimed(); setWhen(s, 'after', v); return touch(); }
      let h = await ui.ask(qt('q_ask_wait'), tm ? String(hoursOf(tm.availableAfter)) : '');
      if (h == null) return;
      h = Number(h); if (!Number.isFinite(h) || !(h > 0) || h * 3600 > 2147483647) return;
      dropTimed(v); setWhen(s, 'timed', v, h); touch();
    });
  });
}
export function subMenu(ui, ch, i){
  const L = ch.conditions.AvailableForFinish, subs = subConds(ch), row = subs[i];
  const it = [{a:'goto', n:qt('q_a_goto')}, {a:'when', n:qt('q_a_when')}, {a:'failok', n:qt('ch_failok')}, {a:'finisher', n:(row.isFinisher === true ? '✓ ' : '') + qt('q_ch_fin')}];
  if (i > 0) it.push({a:'up', n:qt('q_a_up')});
  if (i < subs.length - 1) it.push({a:'down', n:qt('q_a_down')});
  it.push({a:'quest', n:qt('q_a_quest')}, {a:'del', n:qt('q_a_del')});
  const gone = () => ui.toast(qt('q_sub_missing', String(row.target).slice(0, 8)), 'bad');
  ui.menu(qt('q_m_row'), it, null, a => {
    if (a === 'goto'){ ui.close(); return Q.db.quests[row.target] ? ui.open(row.target) : gone(); }
    if (a === 'when') return Q.db.quests[row.target] ? whenMenu(ui, Q.db.quests[row.target], ch) : (ui.close(), gone());
    if (a === 'finisher'){ row.isFinisher = row.isFinisher !== true; ui.close(); return touch(); }
    if (a === 'failok'){ row.status = failOk(row) ? (row.status || []).filter(x => x !== 5 && x !== 6) : [...new Set([...(row.status || [4]), 5, 6])];
      if (!row.status.length) row.status = [4]; ui.close(); return touch(); }
    if (a === 'quest') return ui.menu(qt('q_m_sub'), subPick(ch), row.target, v => { row.target = v; subLoc(row); normFin(ch); ui.close(); touch(); });
    keepEnd(ch, () => {
      if (a === 'up' || a === 'down'){ const x = L.indexOf(row), y = L.indexOf(subs[a === 'up' ? i - 1 : i + 1]); [L[x], L[y]] = [L[y], L[x]]; }
      if (a === 'del'){ L.splice(L.indexOf(row), 1); if (row.id) unlinkCondition(ch, row.id); dropLoc(condKeys([row])); }
    });
    normFin(ch); ui.close(); touch();
  });
}
