import { t } from './i18n.js';
import { ui } from './prefs.svelte.js';
import { opensNode, hasNode } from './trig.js';

export const TW = 180, TH = 64, GX = 56;
const GY = 16, LLBL = 42, LGAP = 30;

function rowsOf(doc, id){
  const n = doc.nodes[id], r = [];
  if (id === doc.start) doc.when.forEach(w => r.push({k:'when', to:w.node}));
  n.opts.forEach((o, i) => { r.push({k:'opt', to:o.to, i}); if (o.confirm?.no) r.push({k:'no', to:o.confirm.no, i}); });
  if (n.jump) r.push({k:'auto', to:n.jump});
  if (!r.length) r.push({k:'end'});
  return r;
}
const table = () => Object.create(null);
/* cast = 藏身处角色开口的节点（内容包 hideout\ 里手写的，后台 /api/dlg/cast 给）：也是入口，不然它们会被标成「没接上」 */
export function routeOf(doc, cast = []){
  const R = {rows:table(), edges:[], entry:[], bands:[], P:table(), own:table(), depth:table()};
  doc.order.forEach(id => { R.rows[id] = rowsOf(doc, id); });
  doc.order.forEach(id => R.rows[id].forEach((r, ri) => { if (r.to && hasNode(doc, r.to)) R.edges.push({from:id, to:r.to, ri, k:r.k}); }));
  if (doc.start) R.entry.push({node:doc.start, k:'start', addon:doc.addon ? doc.name || doc.trader || '?' : ''});
  if (doc.first) R.entry.push({node:doc.first, k:'first'});
  doc.triggers.forEach((tr, ti) => { if (tr.node) R.entry.push({node:opensNode(doc, tr), k:tr.kind, tr, ti}); });
  if (hasNode(doc, 'Raid') && !R.entry.some(e => e.node === 'Raid')) R.entry.push({node:'Raid', k:'npc'});
  cast.forEach(n => { if (hasNode(doc, n) && !R.entry.some(e => e.node === n)) R.entry.push({node:n, k:'cast'}); });
  const adj = table(); doc.order.forEach(id => { adj[id] = []; });
  R.edges.forEach(e => adj[e.from].push(e.to));
  R.entry.forEach(e => {
    if (!hasNode(doc, e.node) || R.own[e.node] != null) return;
    const bi = R.bands.length, b = {root:e.node, cols:[]}, q = [e.node];
    R.own[e.node] = bi; R.depth[e.node] = 0;
    while (q.length){
      const id = q.shift();
      (b.cols[R.depth[id]] ??= []).push(id);
      adj[id].forEach(to => { if (R.own[to] == null){ R.own[to] = bi; R.depth[to] = R.depth[id] + 1; q.push(to); } });
    }
    R.bands.push(b);
  });
  const orphans = doc.order.filter(id => R.own[id] == null);
  if (orphans.length){ orphans.forEach(id => { R.own[id] = R.bands.length; R.depth[id] = 0; }); R.bands.push({root:null, cols:[orphans]}); }
  let y = 0;
  R.bands.forEach(b => {
    b.y = y;
    b.cols.forEach((col, ci) => col.forEach((id, ri) => { R.P[id] = {x:ci * (TW + GX), y:y + LLBL + ri * (TH + GY)}; }));
    b.h = LLBL + Math.max(...b.cols.map(c => c.length * (TH + GY) - GY));
    y += b.h + LGAP;
  });
  return R;
}

export const portY0 = (ri, len) => 20 + 22 * (ri + .5) / len;
export function linkD(R, e){
  const a = R.P[e.from], b = R.P[e.to], x1 = a.x + TW, y1 = a.y + portY0(e.ri, R.rows[e.from].length), x2 = b.x + 14, y2 = b.y + 31;
  if (b.x > a.x + TW - 4){ const xm = Math.round(x1 + Math.min(24, (b.x - x1) / 2)); return `M${x1} ${y1}H${xm}V${y2}H${x2}`; }
  const yb = Math.max(a.y, b.y) + TH + 4;
  return `M${x1} ${y1}H${x1 + 12}V${yb}H${b.x - 18}V${y2}H${x2}`;
}
export function bounds(doc, R){
  let x0 = Infinity, y0 = Infinity, x1 = -Infinity, y1 = -Infinity;
  doc.order.forEach(id => { const p = R.P[id]; x0 = Math.min(x0, p.x); y0 = Math.min(y0, p.y - LLBL); x1 = Math.max(x1, p.x + TW); y1 = Math.max(y1, p.y + TH); });
  return {x:x0, y:y0, w:x1 - x0, h:y1 - y0};
}

const PLACES = {Sandbox_high:['中心区 21+', 'Ground Zero 21+'], IntelligenceCenter:['情报中心', 'Intel Center'], Security:['安保', 'Security'], Gym:['健身房', 'Gym'],
  bigmap:['海关', 'Customs'], Woods:['森林', 'Woods'], Interchange:['立交桥', 'Interchange'], Shoreline:['海岸线', 'Shoreline'], factory4_day:['工厂', 'Factory'],
  factory4_night:['工厂（夜）', 'Night Factory'], RezervBase:['储备站', 'Reserve'], Lighthouse:['灯塔', 'Lighthouse'], TarkovStreets:['塔科夫街区', 'Streets of Tarkov'],
  laboratory:['实验室', 'The Lab'], Sandbox:['中心区', 'Ground Zero'], Sandbox_start:['中心区（新手）', 'Ground Zero (tutorial)'], RestSpace:['休息区', 'Rest space'],
  Labyrinth:['迷宫', 'The Labyrinth'], MedStation:['医疗站', 'Medstation'], Workbench:['工作台', 'Workbench'], Kitchen:['营养站', 'Nutrition unit'],
  Library:['图书馆', 'Library'], ShootingRange:['靶场', 'Shooting range'], Generator:['发电机', 'Generator'], WaterCloset:['卫生间', 'Lavatory']};
const one = p => p === '*' ? t('anyMap') : PLACES[p]?.[ui.lang === 'en' ? 1 : 0] || p;
export const place = p => { const l = String(p || '').split(',').filter(Boolean); return l.length > 1 ? one(l[0]) + ' +' + (l.length - 1) : one(l[0] || '*'); };
export const entryTag = e => e.k === 'start' ? (e.addon ? 'ADDON' : 'START') : e.k === 'first' ? 'FIRST' : e.k === 'npc' ? 'RAID NPC' : e.k === 'cast' ? 'HIDEOUT NPC'
  : (e.k === 'raid' ? 'RAID · ' : 'HIDEOUT · ') + place(e.tr.place);
export const entryLong = e => e.k === 'start' ? (e.addon ? t('e_addon', e.addon) : t('e_start')) : e.k === 'first' ? t('e_first') : e.k === 'npc' ? t('e_npc')
  : e.k === 'cast' ? t('e_cast') : t(e.k === 'raid' ? 'e_raid' : 'e_hideout') + ' · ' + place(e.tr.place);
export function laneName(R, b){
  const e = b && b.root && R.entry.find(x => x.node === b.root);
  return !b || !b.root ? t('orphan') : e ? entryLong(e) : b.root;
}
