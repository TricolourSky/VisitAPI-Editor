import { isReserved, LANGS, qids, npcAt, okName, isExt } from './dlg.js';
import { isEmptyNode, trigRules, questOf, gateQ, gateS, gateX, isVisit, opensNode, hasNode, putNode } from './trig.js';
import { optRules, optActs } from './optrules.js';
import { secOk } from './motion.js';
export { okName, isExt };

export const nodeOrder = doc => { const o = (doc.order || []).filter(n => hasNode(doc, n)); for (const n of Object.keys(doc.nodes)) if (!o.includes(n)) o.push(n); return o; };
const own = o => Object.fromEntries(Object.entries(o).filter(([k]) => !k.startsWith('_')));
export const docJson = doc => ({
  trader:doc.trader, name:doc.name, start:doc.start, addon:!!doc.addon,
  first:doc.first || null, when:(doc.when || []).map(w => ({node:w.node, conds:w.conds})), tab:doc.tab || null, tabS:doc.tabS || [],
  scene:doc.scene || null, actor:doc.actor || null,
  headRaw:(doc.headRaw || []).map(e => ({k:e.k, i:e.i || 0, v:e.v ?? null, raw:e.raw ?? null})),
  triggers:(doc.triggers || []).map(t => t && own(t)), alias:doc.alias, aliasOrder:doc.aliasOrder,
  nameTr:doc.nameTr || null, trigTr:(doc.triggers || []).map((_, i) => doc.trigTr?.[i] || null),
  locKeep:doc.locKeep || {}, locHead:doc.locHead || {}, locKeepHead:doc.locKeepHead || {}, finalNewline:doc.finalNewline ?? true, locked:doc.locked || [],
  nodes:nodeOrder(doc).map(nm => { const n = doc.nodes[nm]; return {name:nm, bg:n.bg, bgm:n.bgm || null, npc:n.npc || '', audio:n.audio || null,
    anim:n.anim || null, voice:n.voice || null, voiceSec:n.voiceSec || null, jump:n.jump,
    raw:n.raw ?? null, npcRaw:n.npcRaw ?? null, npcTr:n.npcTr || null, narr:n.narr, npcAt:n.npcAt ?? null, opts:n.opts, lead:n.lead, npcLead:n.npcLead,
    jumpLead:n.jumpLead, tail:n.tail}; })
});
export const docSnap = doc => JSON.stringify(docJson(doc));
export const headSnap = doc => (doc.headRaw || []).map(h => ({h, k:h.k, i:h.i || 0, v:h.v ?? null, raw:h.raw ?? null}));
export function adoptAliases(doc, d, sent = headSnap(doc)){
  const have = new Set(doc.aliasOrder || []), fresh = (d.aliasOrder || []).filter(a => !have.has(a)), addon = !!d.addon && !doc.addon;
  if ((!fresh.length && !addon) || !Array.isArray(d.headRaw)) return;
  if (addon) doc.addon = true;
  doc.alias = {...doc.alias}; fresh.forEach(a => { doc.alias[a] = d.alias[a]; });
  doc.aliasOrder = [...d.aliasOrder];
  const H = [...(doc.headRaw || [])]; let k = 0, after = null, at = -1;
  for (const h of d.headRaw){
    const m = sent[k], rec = {k:h.k, i:h.i || 0, v:h.v ?? null, raw:h.raw ?? null};
    if (m && m.k === rec.k && m.i === rec.i && m.v === rec.v && m.raw === rec.raw){ after = m.h; at = -1; k++; continue; }
    if (at < 0) at = after && H.includes(after) ? H.indexOf(after) : lastOf(H, ['quest', ...HEADK]);
    H.splice(++at, 0, rec);
  }
  doc.headRaw = H;
}

export const targetLabel = (to, T, bad = '') => isReserved(to) ? to + ' · ' + T('rsv_' + to.slice(1)) : isExt(to) ? '↗ ' + to : '⚠ ' + to + bad;
const isQid = s => /^[0-9a-f]{24}$/.test(String(s || ''));

const TAIL_RE = /(^|\s)((->|bg|if|ifnot|ifvar|done|setstatus|accept|complete|standing|handover|ifitems|confirm|audio|bgm|anim|voice)\s+\S+|voice\s+\S+\s+[-+]?(\d+\.?\d*([eE][-+]?\d+)?|\.\d+([eE][-+]?\d+)?|[Ii][Nn][Ff][Ii][Nn][Ii][Tt][Yy]|[Nn][Aa][Nn])|set\s+[^\s=]+=\S*|ifitems|once|always)$/;
const badText = s => { s = String(s || '').trim(); return /[\r\n]/.test(s) || TAIL_RE.test(s) || (s.split('"').length - 1) % 2 === 1; };
const badNpc = s => /^([->#]|<[^>]+>)/.test(String(s || '').trim());
export const itemsDead = o => !!o.ifitems && !o.ifitems.q && !optActs(o).some(a => a.kind === 'handover');
export const voiceOrphan = n => !String(n.npc || '').trim() && !!n.audio;
export const motionOrphan = n => !String(n.npc || '').trim() && !!(n.anim || n.voice);
export const tabDead = doc => (doc.tabS || []).length > 0 && doc.tabS.every(s => s === 0);
export const ISSUE_CATS = ['lock', 'build', 'broken', 'qid', 'stop', 'text', 'dead', 'shift', 'loc', 'buildw', 'orphan'];
export function issues(doc, path, R, c = {}){
  const out = [], add = (cat, where, msg, go) => out.push({cat, where, msg, go});
  const al = x => doc.alias?.[x] || x, q = (where, s, go) => qids(s).forEach(x => { const r = al(x); if (r && !isQid(r)) add('qid', where, r, go); });
  const trBad = (bag, where, go) => Object.entries(bag || {}).forEach(([l, v]) => { if (/[\r\n]/.test(String(v || ''))) add('text', `${where} ${l}`, v, go); });
  const x = {doc, add, q, trBad, c};
  trBad(doc.nameTr, 'trader', {head:true});
  nodeOrder(doc).forEach(n => nodeIssues(x, n, R));
  trigIssues(x);
  headIssues(x);
  fileIssues(doc, path, add);
  return out;
}
function nodeIssues(x, n, R){
  const {doc, add, trBad} = x, d = doc.nodes[n], at = npcAt(d);
  if (badText(d.npc) || badNpc(d.npc)) add('text', `<${n}>`, d.npc, {node:n, beat:at});
  if (voiceOrphan(d)) add('text', `<${n}>`, ['vo_orphan', d.audio], {node:n, beat:at});
  motionIssues(x, n, d, {node:n, beat:at, motion:true});
  trBad(d.npcTr, `<${n}>`, {node:n, beat:at});
  d.narr.forEach((b, i) => { const beat = i < at ? i : i + 1; if (badText(b.text)) add('text', `<${n}> > ${i + 1}`, b.text, {node:n, beat}); trBad(b.tr, `<${n}> > ${i + 1}`, {node:n, beat}); });
  d.opts.forEach((o, i) => optIssues(x, o, `<${n}> #${i + 1}`, {node:n, beat:at, opt:i}));
  target(x, d.jump, `<${n}> ->`, {node:n, beat:at, auto:true});
  if (R && R.bands[R.own[n]] && !R.bands[R.own[n]].root) add('orphan', `<${n}>`, ['is_orphan'], {node:n});
}
function motionIssues({add, c}, n, d, go){
  if (motionOrphan(d)){ add('text', `<${n}>`, ['mo_orphan', [d.anim, d.voice].filter(Boolean).join(' · ')], go); return; }
  if (d.voice && d.voiceSec && !secOk(d.voiceSec)) add('text', `<${n}> voice`, ['mo_sec_bad', d.voice, d.voiceSec], go);
  ['anim', 'voice'].forEach(k => { const m = c.motion?.(d, k); if (m) add('dead', `<${n}> ${k}`, m, go); });
}
function target(x, to, where, go){
  const {doc, add, c} = x;
  if (!to || isReserved(to)) return;
  if (isExt(to)){ const why = c.extBad?.(to); if (why) add('broken', where, `→ '${to}' (${why})`, go); return; }
  if (!hasNode(doc, to)) add('broken', where, `→ '${to}'`, go);
  else if (isEmptyNode(doc.nodes[to])) add('stop', where, ['tr_r_empty', to], go);
}
function optIssues(x, o, w, go){
  const {doc, add, q, trBad, c} = x;
  target(x, o.to, w, go);
  if (o.confirm?.no && !hasNode(doc, o.confirm.no)) add('broken', w + ' confirm', `→ '${o.confirm.no}'`, go);
  else if (o.confirm?.no && isEmptyNode(doc.nodes[o.confirm.no])) add('stop', w + ' confirm', ['tr_r_empty', o.confirm.no], go);
  optActs(o).forEach(a => q(`${w} ${a.kind}`, a.q, go));
  if (o.ifitems?.q) q(`${w} ifitems`, o.ifitems.q, go);
  [o.gate, o.gate2].filter(Boolean).forEach(g => q(`${w} ${g.kind}`, g.q, go));
  if (o.setst) q(`${w} setstatus`, o.setst.q, go);
  if (o.done && !/^[0-9a-f]{24}$/i.test(String(o.done).trim())) add('text', `${w} done`, o.done, go);
  else if (o.done && c.doneOwner?.(o.done) === '') add('stop', w, ['dn_gone', String(o.done).slice(0, 8)], go);
  if (badText(o.t)) add('text', w, o.t, go);
  trBad(o.tr, w, go);
  if (o.confirm?.key && /[\s,|]|->/.test(o.confirm.key)) add('text', w + ' confirm', o.confirm.key, go);
  if (o.confirm?.no && !okName(o.confirm.no)) add('text', w + ' confirm ->', o.confirm.no, go);
  if (itemsDead(o)) add('stop', w, ['items_dead'], go);
  if (c.kindOf) optRules(doc, o, c).filter(r => r[0] === 'bad').forEach(r => add('stop', w, r.slice(1), go));
}
function headIssues({doc, add, q}){
  const gone = (k, id) => {
    if (id && !hasNode(doc, id)) add('broken', k, `→ '${id}'`, {head:true});
    else if (id && isEmptyNode(doc.nodes[id])) add('stop', k, ['h_empty', id], {head:true});
  };
  gone('start', doc.start);
  gone('first', doc.first);
  (doc.when || []).forEach((w, i) => gone(`when ${i + 1}`, w.node));
  if (doc.tab){ q('tab', doc.tab, {head:true}); if (tabDead(doc)) add('dead', 'tab', ['dead_tab_locked'], {head:true}); }
}
function trigIssues(x){
  const {doc, add, q, trBad, c} = x;
  doc.triggers.forEach((t, k) => {
    const w = `trigger ${k + 1}`, go = {trig:k};
    trBad(doc.trigTr?.[k], w, go);
    ['accept', 'finish', 'start', 'fail'].forEach(a => { if (t[a]) q(`${w} ${a}`, t[a], go); });
    if (t.gate) q(`${w} if`, gateQ(t), go);
    if (t.node && t.node !== '@start' && !hasNode(doc, t.node)) add('broken', w, `→ '${t.node}'`, go);
    const gs = gateS(t), gx = gateX(t);
    if (gs.length && !gx.length && gs.every(s => s === 0)) add('dead', w, ['dead_gate_locked'], go);
    const fk = t.finish ? c.kindOf?.(t.finish) : undefined, reach = fk !== undefined && isVisit(t, fk);
    const act = t.enter && (t.node || t.accept || t.fail || (t.finish && !reach));
    if ((t.x == null || t.y == null || t.z == null) && !act) add('dead', w, ['dead_trig_noxy'], go);
    trigCard(x, t, w, go);
  });
}
const TRIG_LISTED = ['tr_r_node', 'tr_r_noxy', 'tr_r_noxy_h', 'tr_r_hidbox'], TRIG_CAT = {tr_r_noq:'dead', tr_r_big:'text'};
function trigCard({doc, add, c}, t, w, go){
  if (!c.kindOf) return;
  const rules = trigRules(t, {doc, kind:c.kindOf(questOf(t)), qn:c.qn, done:c.doneOf?.(gateQ(t))});
  rules.filter(r => r[0] === 'bad' && !TRIG_LISTED.includes(r[1])).forEach(r => add(TRIG_CAT[r[1]] || 'stop', w, r.slice(1), go));
}
function fileIssues(doc, path, add){
  const base = String(path || '').split('/').pop();
  if (path && !/\.demo$/i.test(base) && (String(path).includes('/') || !/^[0-9a-f]{24}\.dlg$/i.test(base))) add('dead', base, ['dead_file'], null);
  (doc.locked || []).forEach(m => add('lock', '', m, null));
  Object.entries(doc.locKeep || {}).forEach(([l, rows]) => { if (rows?.length) add('dead', `.${l}.loc`, ['loc_keep', rows.length], null); });
  Object.entries(doc.locShift || {}).forEach(([l, rows]) => (rows || []).forEach(r => {
    const node = String(r.key || '').replace(/\.\d+$/, '');
    add('shift', `.${l}.loc ${r.key}`, ['loc_shift', r.was, r.now], hasNode(doc, node) ? {node} : null);
  }));
  Object.entries(doc.locDrop || {}).forEach(([l, k]) => { if (k) add('loc', `.${l}.loc`, ['loc_drop', k], null); });
  if (trBags(doc).some(([k, h]) => h[k]?.ch)) add('dead', '.ch.loc', ['lt_ch_drop'], null);
}

export function findHits(doc, q){
  q = String(q || '').trim().toLowerCase(); if (!q) return [];
  const has = s => String(s || '').toLowerCase().includes(q), hits = [];
  for (const n of nodeOrder(doc)){
    const d = doc.nodes[n];
    if (n.toLowerCase().includes(q)){ hits.push({n, s:''}); continue; }
    const texts = [d.npc, ...Object.values(d.npcTr || {}), ...d.narr.flatMap(b => [b.text, ...Object.values(b.tr || {})]), ...d.opts.flatMap(o => [o.t, ...Object.values(o.tr || {})])];
    const m = texts.find(has); if (m !== undefined) hits.push({n, s:String(m)});
  }
  return hits;
}

export const blankNode = name => ({name, bg:'', narr:[], npc:'', npcAt:null, jump:null, opts:[], lead:[], npcLead:[], jumpLead:[], tail:[]});
export function addNode(doc){
  let i = 1; while (hasNode(doc, 'node' + i)) i++;
  const name = 'node' + i;
  doc.nodes[name] = blankNode(name);
  (doc.order ??= []).push(name);
  return name;
}
export function renameNode(doc, old, neo){
  const next = {}; Object.entries(doc.nodes).forEach(([k, v]) => putNode(next, k === old ? neo : k, v));
  next[neo].name = neo; doc.nodes = next;
  doc.order = (doc.order || []).map(k => k === old ? neo : k);
  Object.values(doc.nodes).forEach(n => { if (n.jump === old) n.jump = neo; n.opts.forEach(o => { if (o.to === old) o.to = neo; if (o.confirm?.no === old) o.confirm.no = neo; }); });
  if (doc.start === old) doc.start = neo;
  if (doc.first === old) doc.first = neo;
  doc.when.forEach(w => { if (w.node === old) w.node = neo; });
  doc.triggers.forEach(t => { if (t && t.node === old) t.node = neo; });
}
export function delNode(doc, gone){
  delete doc.nodes[gone]; doc.order = (doc.order || []).filter(k => k !== gone);
  Object.values(doc.nodes).forEach(n => { if (n.jump === gone) n.jump = ''; n.opts.forEach(o => { if (o.to === gone) o.to = ''; if (o.confirm?.no === gone) o.confirm.no = null; }); });
  if (doc.start === gone) doc.start = doc.order[0];
}

export function jumpHow(n){
  if (!n?.jump) return '';
  const line = !!String(n.npc || '').trim();
  if (line && n.narr.length > npcAt(n)) return n.opts.length ? 'lost' : 'ok';
  return line ? 'flash' : n.narr.length ? 'ok' : 'nowhere';
}

export function swapBeat(n, b){
  const at = npcAt(n);
  if (b < 0 || b + 1 > n.narr.length) return;
  if (b === at){ n.npcAt = at + 1; return; }
  if (b + 1 === at){ n.npcAt = at - 1; return; }
  const i = b < at ? b : b - 1;
  [n.narr[i], n.narr[i + 1]] = [n.narr[i + 1], n.narr[i]];
}
export function delBeat(n, beat){
  const at = npcAt(n);
  if (beat === at) return beat;
  n.narr.splice(beat < at ? beat : beat - 1, 1);
  if (beat < at) n.npcAt = at - 1;
  return Math.min(beat, n.narr.length);
}
export function addNarr(n, before){
  const at = npcAt(n);
  if (before){ n.narr.splice(at, 0, {text:'', bg:''}); n.npcAt = at + 1; return at; }
  n.narr.push({text:'', bg:''}); if (n.npcAt == null) n.npcAt = at;
  return n.narr.length;
}

export const bgCut = s => { s = String(s || ''); return s.endsWith(' once') || s.endsWith(' loop') ? s.slice(0, s.lastIndexOf(' ')).trimEnd() : s; };
export const bgOnce = s => String(s || '').endsWith(' once');
export const bgWith = (f, o) => f && o ? f + ' once' : f;
export const bgVid = s => /\.(mp4|webm|m4v|mov)$/i.test(bgCut(s));
export const bgSame = (v, name) => bgCut(v).toLowerCase() === String(name || '').toLowerCase();
export const BG_NONE = 'none';
export const bgIsNone = s => bgCut(s).trim().toLowerCase() === BG_NONE;

export function trBags(doc){
  const bags = []; if (doc.name) bags.push(['nameTr', doc, doc.name]);
  (doc.triggers || []).forEach((t, i) => { if (t.prompt) bags.push([i, doc.trigTr || [], t.prompt]); });
  Object.values(doc.nodes).forEach(d => { if (d.npc) bags.push(['npcTr', d, d.npc]); d.narr.forEach(b => { if (b.text) bags.push(['tr', b, b.text]); }); d.opts.forEach(o => { if (o.t) bags.push(['tr', o, o.t]); }); });
  return bags;
}
export function docLangs(doc, added){
  const s = new Set(added); trBags(doc).forEach(([k, h]) => Object.entries(h[k] || {}).forEach(([l, v]) => { if (v) s.add(l); }));
  return LANGS.filter(l => s.has(l));
}
export function setTr(host, key, lang, v){
  const d = host[key] || (host[key] = {});
  if (v.trim()) d[lang] = v; else { delete d[lang]; if (!Object.keys(d).length) delete host[key]; }
}

const HEADK = ['trader', 'start', 'scene', 'first', 'when', 'tab', 'actor'];
const lastOf = (H, ks) => H.reduce((at, h, i) => ks.includes(h.k) ? i : at, -1);
const putAfter = (H, ks, ...recs) => H.splice(lastOf(H, ks) + 1, 0, ...recs);
export function ensureHead(doc, k){
  const H = doc.headRaw; if (H.some(h => h.k === k)) return;
  if (lastOf(H, HEADK) >= 0){ putAfter(H, HEADK, {k, i:0}); return; }
  const body = H.findIndex(h => h.k === 'quest' || h.k === 'trigger');
  H.splice(body >= 0 ? body : H.length, 0, {k, i:0});
}
export function setHead(doc, k, v){ doc[k] = v || null; if (v) ensureHead(doc, k); }
export function dropHead(doc, k, i){
  (k === 'when' ? doc.when : doc.triggers).splice(i, 1);
  if (k === 'trigger' && doc.trigTr) doc.trigTr.splice(i, 1);
  doc.headRaw = doc.headRaw.filter(h => !(h.k === k && h.i === i));
  doc.headRaw.forEach(h => { if (h.k === k && h.i > i) h.i--; });
  if (k === 'trigger' && !doc.headRaw.some(h => h.k === 'trigger')) doc.headRaw = doc.headRaw.filter(h => !h.fresh);
}
export function addWhen(doc, node){
  doc.when.push({node, conds:[{f:'level', le:false, v:4}]});
  const H = doc.headRaw;
  putAfter(H, lastOf(H, ['when']) >= 0 ? ['when'] : ['first', 'scene', 'start', 'trader'], {k:'when', i:doc.when.length - 1});
}
export const condText = w => (w.conds || []).map(c => c.f + (c.le ? '<=' : '>=') + c.v).join(' ');
const COND_RE = /(level|standing)\s*(>=|<=)\s*([-+\d.]+)/g;
export function parseConds(v){
  const conds = [...String(v).matchAll(COND_RE)].map(m => ({f:m[1], le:m[2] === '<=', v:Number(m[3])}));
  return conds.length && conds.every(c => Number.isFinite(c.v) && (c.f !== 'level' || Number.isInteger(c.v)))
    && !String(v).replace(COND_RE, '').trim() ? conds : null;
}
export function addTrigger(doc, node){
  doc.triggers.push({kind:'raid', place:'Sandbox,Sandbox_start,Sandbox_high', x:null, y:null, z:null, node, dist:'3', enter:'', once:false, auto:false,
    accept:'', finish:'', start:'', fail:'', gate:'', done:'', prompt:'', zone:'', raw:null, c0:null});
  const i = doc.triggers.length - 1, H = doc.headRaw;
  if (lastOf(H, ['trigger']) >= 0) putAfter(H, ['trigger'], {k:'trigger', i});
  else putAfter(H, ['quest', ...HEADK], {k:'raw', i:0, v:'', fresh:true}, {k:'trigger', i});
  return i;
}
export const countTrigsOn = (doc, name) => doc.triggers.filter(t => opensNode(doc, t) === name).length;
