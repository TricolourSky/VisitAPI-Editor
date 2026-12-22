import { Q, touch, put, NEWID, qt, qtrader, qmap, qsetLocSync, subConds, createQuest, addSub, setWhen, normFin, condBase, counter } from '../../shared/quest/index.js';
import { post } from '../../lib/api.js';
import { dlg } from '../../lib/dialogue.svelte.js';
import { qids } from '../../lib/dlg.js';
import { blankNode } from '../../lib/dlgedit.js';
import { optActs } from '../../lib/optrules.js';
import { hasNode } from '../../lib/trig.js';
import { qlabel } from '../../lib/questref.svelte.js';
import { chDlgOpen, chAddon } from './chap.svelte.js';

export const STEP_KINDS = ['visit', 'wait', 'talk', 'transit', 'raw'];
export const STEP_SIZE = {pt:[2, 1.8, 2], room:[10, 3, 10], area:[30, 6, 30]};
export const stepForm = (ch, k) => { const last = subConds(ch).at(-1)?.target || '';
  return {k, after:last, into:last, node:'', end:-1, min:'60', name:'', f11:'', text:'', size:'room', map:Q.db.exits?.[0]?.map || ''}; };
export function stepEnds(doc, name){
  const out = [], seen = new Set(), todo = [name];
  while (todo.length){
    const n = todo.shift(); if (seen.has(n) || !hasNode(doc, n)) continue; seen.add(n);
    doc.nodes[n].opts.forEach(o => { if (o.to && hasNode(doc, o.to)) todo.push(o.to); else if (!o.to || o.to === '@close') out.push({n, o}); });
  }
  return out;
}
const endPick = (doc, S) => { const E = stepEnds(doc, S.node); return E[+S.end] || E.at(-1) || null; };
function endTaken(doc, S){
  if (!S.node || !hasNode(doc, S.node)) return '';
  const e = endPick(doc, S), a = e && optActs(e.o).find(x => x.kind === 'complete' && qids(x.q).length);
  return a ? qt('st_end_taken', `<${e.n}> ${e.o.t || ''}`.trim(), qlabel(qids(a.q)[0])) : '';
}
function addAct(o, kind, q){
  if (!o.act) o.act = {kind, q};
  else if (o.act.kind === kind) o.act.q = q;
  else { o.extraActs ??= []; o.extraActs.push({kind, q}); }
}
const F11 = /\(\s*(-?[\d.]+)\s*,\s*(-?[\d.]+)\s*,\s*(-?[\d.]+)\s*\)(?:.*?location=(\w+))?/;
const opt = (t, to, extra) => ({t, to, act:null, gate:null, gate2:null, once:false, always:false, standing:null, setst:null, ifitems:null,
  setvar:null, ifvar:null, done:null, confirm:null, lead:[], ...extra});

export async function stepApply(ch, S){
  const tn = qtrader(ch.traderId) || '', doc = dlg.doc, talk = S.k === 'talk' || S.k === 'wait';
  if (talk && !chDlgOpen(ch)) return qt('st_need_dlg');
  if (talk && chAddon(ch)) return qt('st_addon');
  if (talk && !Q.db.quests[S.after]) return qt('st_need_prev');
  if (talk && !hasNode(doc, doc.start)) return qt('st_bad_start');
  const taken = talk && endTaken(doc, S); if (taken) return taken;

  const quest = (name, desc) => {
    const id = createQuest(Q.db.owner[ch._id], ch.traderId, true), q = Q.db.quests[id]; q.QuestName = name;
    for (const l of ['ch', 'en']){ const T = (Q.db.locales[l] ??= {}); T[q.name] = name; T[q.description] = desc; T[q.successMessageText] = ''; }
    addSub(id, ch); return q;
  };
  const goal = (q, target, status, text) => { const c = {conditionType:'Quest', ...condBase(), target, status, value:1};
    q.conditions.AvailableForFinish.push(c); normFin(q); qsetLocSync(c.id, text); };
  const place = (after, ids) => { const L = ch.conditions.AvailableForFinish;
    const rows = ids.map(id => L.splice(L.findIndex(c => c.target === id), 1)[0]), at = L.findIndex(c => c.target === after);
    L.splice(at + 1, 0, ...rows);
    if (L[at]?.isFinisher){ L[at].isFinisher = false; rows.at(-1).isFinisher = true; }
    normFin(ch); };
  const talkTo = (text, extra) => {
    let name = S.node, end = null;
    if (!name || !hasNode(doc, name)){
      let i = 1; while (hasNode(doc, 'step' + i)) i++; name = 'step' + i;
      doc.nodes[name] = {...blankNode(name), npc:qt('st_ph_npc')};
      doc.order ??= []; doc.order.push(name);
    } else end = endPick(doc, S)?.o || null;
    if (!end){ doc.nodes[name].opts.push(opt(qt('st_ph_end'), null)); end = doc.nodes[name].opts.at(-1); }
    const heads = [...new Set([doc.start, ...(doc.when || []).map(w => w.node)])].filter(h => hasNode(doc, h));
    for (const h of heads){
      const R = doc.nodes[h].opts, at = R.findIndex(o => o.to === '@trade' || (!o.to && !o.act));
      R.splice(at < 0 ? R.length : at, 0, opt(text, name, structuredClone(extra)));
    }
    return end;
  };

  if (S.k === 'talk'){
    const q = quest(String(S.name || '').trim() || qt('st_talk_name', tn), qt('st_talk_desc', tn));
    setWhen(q, 'after', S.after); put(q, 'visitapi.dialogOnly', true); goal(q, S.after, [4], qt('st_talk_obj', tn)); place(S.after, [q._id]);
    addAct(talkTo(qt('st_talk_opt', tn), {gate:{kind:'if', q:q._id, s:[2, 3]}}), 'complete', q._id);
  }
  if (S.k === 'wait'){
    const h = Math.max(1, +S.min || 60) / 60, w = quest(qt('st_wait_wname'), qt('st_wait_wdesc', tn)), r = quest(qt('st_wait_rname'), qt('st_wait_rdesc', tn));
    setWhen(w, 'after', S.after); put(w, 'visitapi.autoFinish', true); goal(w, r._id, [2, 4], qt('st_wait_wobj', tn));
    setWhen(r, 'timed', S.after, h); put(r, 'visitapi.dialogOnly', true); goal(r, S.after, [4], qt('st_wait_robj', tn)); place(S.after, [w._id, r._id]);
    addAct(talkTo(qt('st_wait_opt', tn), {act:{kind:'accept', q:r._id}}), 'complete', r._id);
  }
  if (S.k === 'visit'){
    const q = Q.db.quests[S.into]; if (!q) return qt('st_need_prev');
    const m = F11.exec(S.f11 || ''); if (!m || !m[4]) return qt('st_visit_bad');
    const [sx, sy, sz] = STEP_SIZE[S.size] || STEP_SIZE.room, id = 'zone_' + NEWID().slice(0, 10);
    try {
      Q.db.zones = (await post('/api/quests/zone', {id, map:m[4], x:+m[1], y:+m[2] - 1.45 + sy / 2, z:+m[3], sx, sy, sz})).zones;
    } catch (e){ return qt('st_zone_fail') + ' ' + e.message; }
    const L = ((q.conditions ??= {}).AvailableForFinish ??= []);
    const c = {...counter({conditionType:'VisitPlace', id:NEWID(), target:id, value:1}), index:L.length};
    L.push(c); qsetLocSync(c.id, String(S.text || '').trim() || qt('st_visit_text'));
  }
  if (S.k === 'transit'){
    const q = Q.db.quests[S.into], e = (Q.db.exits || []).find(x => x.map === S.map);
    if (!q) return qt('st_need_prev');
    if (!e) return '';
    const L = ((q.conditions ??= {}).AvailableForFinish ??= []);
    const c = {...counter({conditionType:'ExitStatus', id:NEWID(), status:['Transit']}), index:L.length};
    c.counter.conditions.push({conditionType:'Location', id:NEWID(), target:[S.map]});
    L.push(c); qsetLocSync(c.id, String(S.text || '').trim() || qt('st_transit_text', qmap(e.id)));
  }
  touch();
  return null;
}
