import { dlg, select, beatsOf, roSay } from '../../lib/dialogue.svelte.js';
import { qids } from '../../lib/dlg.js';
import { optActs } from '../../lib/optrules.js';
import { hasNode } from '../../lib/trig.js';
import { go, sayBox, toast } from '../../lib/shell.svelte.js';
import { Q, touch, load, createQuest, setWhen, addSub, oneEnd, subConds, chaptersOf, chapters, normFin, unlinkCondition, dropLoc, condKeys,
  qafter, qafterL, qtimedIn, qsetText, dig, put, qt } from '../../shared/quest/index.js';
import { P } from '../../pages/quest/page.svelte.js';
import { t } from '../copy.js';

export const DW = $state({id:null, mode:'', tab:'card'});
export const back = $state({node:null});
let snap = '', links = null, doc0 = null, cur0 = null;
const libSnap = () => JSON.stringify([Q.db.quests, Q.db.locales, Q.db.owner]);
export const dwq = () => (Q.rev, DW.id && Q.db?.ok ? Q.db.quests[DW.id] ?? null : null);
export const dwStale = () => dlg.doc !== doc0;

export async function drawerNew(pick, act){
  /* 4.1.6 的预览只能看：不在选项上挂新任务 —— 挂了选项也会整份退回，新建的任务却留在任务库里 */
  if (dlg.conv){ roSay(); return; }
  if (!Q.db) await load();
  if (!Q.db?.ok) return sayBox(t('m_qid_nodb'));
  const s = libSnap(), l = linksNow(), c0 = Q.cur, ch = guessChap();
  const id = createQuest(ch ? Q.db.owner[ch] : guessFile(), dlg.doc.trader || ''), q = Q.db.quests[id];
  if (ch) place(q, ch, lastStep(ch, id));
  if (act !== 'accept') setWhen(q, ch && prevOf(q, ch) ? 'after' : 'auto', ch ? prevOf(q, ch) : '');
  pick(id);
  open(id, 'new', s, l, c0);
}
export async function drawerEdit(id){
  if (!Q.db) await load();
  if (!Q.db?.ok || !Q.db.quests[id]) return sayBox(t('qd_gone'));
  if (DW.id !== id) open(id, 'edit', libSnap(), null, Q.cur);
}
function open(id, mode, s, l, c0){
  snap = s; links = l; doc0 = dlg.doc; cur0 = c0;
  Object.assign(DW, {id, mode, tab:'card'}); Q.cur = id; dlg.sheet = null; touch();
}
export const dwDone = () => { DW.id = null; };
export function dwCancel(){
  if (!DW.id) return;
  const [q, l, o] = JSON.parse(snap);
  if (DW.mode === 'new') unref(DW.id, links);
  Object.assign(Q.db, {quests:q, locales:l, owner:o});
  if (!q[Q.cur]) Q.cur = q[cur0] ? cur0 : Object.keys(q)[0] || null;
  DW.id = null; touch();
}
export function dwFull(){ const id = DW.id; back.node = dlg.cur; DW.id = null; Q.cur = id; P.sheet = 'card'; go('quest'); }
export function goNode(n){ DW.id = null; if (hasNode(dlg.doc, n)) select(n, beatsOf(dlg.doc.nodes[n]).findIndex(b => b.k === 'npc')); }
export function goBack(){ const n = back.node; back.node = null; go('dlg'); goNode(n); }

const LINK = ['act', 'extraActs', 'gate', 'gate2', 'setst'];
function linksNow(){
  const opts = new WeakMap();
  for (const nd of Object.values(dlg.doc.nodes)) for (const o of nd.opts){
    const s = {}; for (const k of LINK) if (Object.hasOwn(o, k)) s[k] = JSON.stringify(o[k]); opts.set(o, s); }
  return {opts, tab:dlg.doc.tab ?? null};
}
function unref(id, L){
  const doc = dlg.doc, uses = a => !!a && qids(a.q).includes(id);
  for (const nd of Object.values(doc.nodes)) nd.opts.forEach(o => {
    if (![...optActs(o), o.gate, o.gate2, o.setst].some(uses)) return;
    const was = L?.opts.get(o);
    if (was){ for (const k of LINK){ if (Object.hasOwn(was, k)) o[k] = JSON.parse(was[k]); else delete o[k]; } return; }
    const acts = optActs(o).filter(a => { const l = qids(a.q).filter(x => x !== id); a.q = l.join(' '); return l.length; });
    o.act = acts.shift() || null; if (o.extraActs) o.extraActs = acts;
    if (o.gate2?.q === id) o.gate2 = null;
    if (o.gate?.q === id){ o.gate = o.gate2 || null; o.gate2 = null; }
    if (o.setst?.q === id) o.setst = null;
  });
  if (doc.tab === id) doc.tab = L?.tab ?? null;
  (doc.triggers || []).forEach(x => {
    if (![x.accept, x.finish, x.start, x.fail, String(x.gate).split('=')[0]].includes(id)) return;
    x.accept = x.accept === id ? '' : x.accept; x.finish = x.finish === id ? '' : x.finish; x.start = x.start === id ? '' : x.start;
    x.fail = x.fail === id ? '' : x.fail;
    if (String(x.gate).split('=')[0] === id){ x.gate = ''; x.done = ''; }
  });
}

export const chapOf = id => (Q.rev, chaptersOf(id)[0] || null);
export const steps = c => subConds(Q.db.quests[c]).map(x => x.target);
export const prevOf = (q, c) => { const s = steps(c), k = s.indexOf(q._id); return k > 0 ? s[k - 1] : ''; };
export const lastStep = (c, except) => steps(c).filter(x => x !== except).at(-1) || '';
function guessChap(){
  const mine = chapters().filter(c => Q.db.quests[c].traderId === dlg.doc.trader), seen = new Set();
  for (const o of dlg.doc.nodes[dlg.cur]?.opts || []) for (const a of [...optActs(o), o.gate, o.gate2, o.setst].filter(Boolean))
    for (const id of qids(a.q)) for (const c of chaptersOf(id)) seen.add(c);
  return mine.filter(c => seen.has(c)).at(-1) || mine.at(-1) || null;
}
function guessFile(){
  const n = {};
  for (const [id, q] of Object.entries(Q.db.quests)) if (q.traderId === dlg.doc.trader && Q.db.owner[id]) n[Q.db.owner[id]] = (n[Q.db.owner[id]] || 0) + 1;
  return Object.keys(n).sort((a, b) => n[b] - n[a])[0] || Object.values(Q.db.owner)[0] || (Q.db.files || [])[0] || 'quests.json';
}
function repoint(s, from, to){
  const v = dig(s, 'visitapi.startAfter');
  if (Array.isArray(v)){ if (!v.includes(from)) return;
    const l = [...new Set(v.map(x => x === from ? to : x).filter(Boolean))];
    if (l.length) put(s, 'visitapi.startAfter', l); else setWhen(s, 'auto'); return; }
  if (v === from) setWhen(s, to ? 'after' : 'auto', to);
}
function follow(q, was, to, c){
  const v = dig(q, 'visitapi.startAfter');
  if (Array.isArray(v) && v.length > 1){ repoint(q, was, to); return; }
  setWhen(q, !c ? 'manual' : to ? 'after' : 'auto', to);
}
export function place(q, c, after){
  const id = q._id, from = chapOf(id), was = from ? prevOf(q, from) : '', fol = !!from && !!was && qafterL(q).includes(was);
  if (from){
    for (const x of steps(from)) if (x !== id && Q.db.quests[x]) repoint(Q.db.quests[x], id, was);
    if (from !== c){
      const C = Q.db.quests[from], L = C.conditions.AvailableForFinish, row = L.find(x => x.conditionType === 'Quest' && x.target === id), end = oneEnd(C) === row;
      L.splice(L.indexOf(row), 1); unlinkCondition(C, row.id); dropLoc(condKeys([row]));
      if (end && subConds(C).length) subConds(C).at(-1).isFinisher = true;
      normFin(C);
    }
  }
  if (!c){ if (fol) follow(q, was, '', null); return; }
  const C = Q.db.quests[c];
  if (!subConds(C).some(x => x.target === id) && !addSub(id, C)){ toast(qt('q_sub_bad'), 'bad'); return; }
  const L = C.conditions.AvailableForFinish, row = L.find(x => x.conditionType === 'Quest' && x.target === id), end = oneEnd(C) === row;
  L.splice(L.indexOf(row), 1);
  const at = after ? L.findIndex(x => x.conditionType === 'Quest' && x.target === after) : -1, head = L.findIndex(x => x.conditionType === 'Quest');
  L.splice(at >= 0 ? at + 1 : head < 0 ? L.length : head, 0, row);
  if (at >= 0 && L[at].isFinisher){ L[at].isFinisher = false; row.isFinisher = true; }
  else if (end && subConds(C).at(-1) !== row){ row.isFinisher = false; subConds(C).at(-1).isFinisher = true; }
  else if (subConds(C).length === 1) row.isFinisher = true;
  normFin(C);
  const s = steps(c), next = s[s.indexOf(id) + 1];
  if (after && next && Q.db.quests[next]) repoint(Q.db.quests[next], after, id);
  if (fol) follow(q, was, prevOf(q, c), c);
}
export const whenOf = (q, c) => qafter(q) ? 'after' : dig(q, 'visitapi.autoStart') === true ? 'auto' : c && qtimedIn(q, Q.db.quests[c]) ? 'timed' : 'manual';
export function dropTimed(q, c){
  if (!c) return;
  const sb = new Set(steps(c)), L = q.conditions?.AvailableForStart || [];
  for (let i = L.length; i--;) if (L[i].conditionType === 'Quest' && +L[i].availableAfter > 0 && sb.has(L[i].target)) L.splice(i, 1);
}
export function setText(q, f, v){
  const k = q[f] || `${q._id} ${f}`, old = (Q.db.locales[Q.lang] || {})[k];
  qsetText(q, f, v);
  for (const [l, L] of Object.entries(Q.db.locales)) if (l !== Q.lang && (!Object.hasOwn(L, k) || L[k] === old)) L[k] = v;
  if (f === 'name') q.QuestName = v;
  touch();
}
const ACT = {accept:'a_accept', complete:'a_complete', handover:'a_handover'};
export function refsOf(id){
  const out = [];
  for (const n of dlg.doc.order) dlg.doc.nodes[n].opts.forEach((o, i) => {
    for (const a of optActs(o)) if (qids(a.q).includes(id)) out.push({n, i, t:o.t, k:ACT[a.kind] || 'qd_k_act'});
    for (const g of [o.gate, o.gate2].filter(Boolean)) if (g.q === id) out.push({n, i, t:o.t, k:g.kind === 'if' ? 'g_if' : 'g_ifnot'});
    if (o.setst?.q === id) out.push({n, i, t:o.t, k:'qd_k_setst'});
  });
  return out;
}
