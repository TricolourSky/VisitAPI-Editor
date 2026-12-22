import { api, post } from '../../lib/api.js';
import { confirmBox, toast } from '../../lib/shell.svelte.js';
import { qt } from './copy.js';

const snap = d => JSON.stringify([d?.quests, d?.locales, d?.owner]);

class QuestStore {
  db = $state.raw(null);
  rev = $state(0);
  cur = $state(null);
  lang = $state('ch');
  base = $state.raw('');
  saving = $state(false);
  said = $state('');
  back = $state(false);
  roots = $state.raw(null);
  links = $state.raw(null);
  imgs = $state.raw(null);
  roles = $state.raw(null);
  chap = $state(null);
  dirty = $derived.by(() => { this.rev; return !!this.db?.ok && snap(this.db) !== this.base; });
}
export const Q = new QuestStore();

let disk = {}, wait = null, restartSaid = false;
export const touch = () => { Q.rev++; Q.said = ''; };
export const curQuest = () => (Q.rev, Q.db?.ok ? Q.db.quests[Q.cur] ?? null : null);

export function load(){
  if (wait) return wait;
  if (Q.db) return Promise.resolve();
  return wait = api('/api/quests').then(d => {
    if (d.ok){
      if (!Q.cur || !d.quests[Q.cur]) Q.cur = Object.keys(d.quests)[0] || null;
      disk = structuredClone(d.rawFiles || {});
      Q.base = snap(d);
    }
    Q.db = d; touch();
  }, e => { Q.db = {ok:false, error:String(e.message)}; }).then(() => {
    wait = null;
    if (!Q.links) linksLoad();
  });
}
export const reload = () => { if (wait) return wait; Q.db = null; return load(); };

export async function save(force){
  document.activeElement?.blur();
  const D = Q.db;
  if (!D?.ok || !Q.dirty) return null;
  if (Q.saving) return qt('q_saving');
  if ((D.issues || []).some(x => x.code === 'dup_id')) return qt('q_dup_nosave');
  const snapshot = snap(D), baseLocales = JSON.parse(Q.base || '[{},{}]')[1] || {};
  const files = structuredClone(disk);
  for (const f of Object.keys(files)) for (const [id, q] of Object.entries(files[f]))
    if (q && typeof q === 'object' && !Array.isArray(q)) delete files[f][id];
  for (const [id, q] of Object.entries(D.quests)){ const f = D.owner[id]; if (f) (files[f] ??= {})[id] = q; }
  const changed = Object.fromEntries(Object.entries(files).filter(([f, v]) => JSON.stringify(v) !== JSON.stringify(disk[f])));
  const locales = Object.fromEntries(Object.entries(D.locales).filter(([l, v]) => JSON.stringify(v) !== JSON.stringify(baseLocales[l])));
  const sent = structuredClone(files);
  Q.saving = true;
  try {
    const d = await post('/api/quests', {stamp:D.stamp, force:force === true, files:changed, locales, baseFiles:disk, baseLocales});
    if (Q.db !== D) return qt('q_dirty');
    D.stamp = d.stamp; D.issues = d.issues || [];
    if (d.files) D.files = d.files;
    Q.base = snapshot; disk = sent; touch();
    Q.said = restartSaid ? 'q_saved' : 'q_saved_restart'; restartSaid = true;
    return null;
  } catch (e){
    if (Q.db !== D) return qt('q_dirty');
    const msg = String(e.message || '');
    if (msg.includes('stale')){ staleAsk(); return qt('q_stale_ask'); }
    return msg.includes('dup_id') ? qt('q_dup_nosave') : qt('q_savefail', msg.slice(0, 80));
  } finally { Q.saving = false; }
}
async function staleAsk(){
  if (await confirmBox(qt('q_stale_ask'), {ok:qt('q_force'), cancel:qt('q_stale_later')})) return save(true);
  if (await confirmBox(qt('q_confirm_reload'), {ok:qt('q_reload')})) reload();
}

export const rootsLoad = () => api('/api/quests/roots').then(d => { Q.roots = d; }, () => { Q.roots = {found:[]}; });
const followers = [];
export const onLibMoved = fn => { followers.push(fn); };
let held = null;
export const libMoved = path => { held = null; Q.roots = null; Q.links = null; Q.back = false; reload(); followers.forEach(f => f(path)); };
export function setRoot(path){
  if (!path) return Promise.resolve(null);
  return post('/api/quests/root', {path})
    .then(r => { libMoved(r?.dir || path); return null; },
      e => qt('q_root_bad', String(e.message).slice(0, 120)));
}
export const switchLib = (back = true) => { held = back && Q.db?.ok ? Q.db : null; Q.back = back; Q.roots = null; Q.db = {ok:false, dir:Q.db?.dir}; };
export const stayLib = () => { Q.back = false; if (!held) return void reload(); Q.db = held; held = null; touch(); };

export const ackTrader = (id, on) => post('/api/quests/trader-ok', {id, on}).then(d => {
  if (!Q.db?.ok) return;
  Q.db.knownTraders = d.known || []; if (Array.isArray(d.issues)) Q.db.issues = d.issues; touch();
}, e => { const m = String(e?.message || e); let j = null; try { j = JSON.parse(m); } catch (x) {}
  toast(qt('q_trader_ack_fail', j ? j.why || j.error || m : m), 'bad'); });

const linksFetch = () => api('/api/quests/links').then(d => { Q.links = d; }, e => { Q.links = {ok:false, error:String(e.message)}; });
let lwait = null;
export const linksLoad = () => lwait ??= linksFetch().then(() => { lwait = null; });
export const linksRescan = () => { if (Q.links) api('/api/quests/links').then(d => { Q.links = d; }, () => {}); };
export function linkApply(file, node, opt, action, questId, add){
  const fresh = Q.links?.stamp ? Promise.resolve(Q.links) : api('/api/quests/links').then(d => (Q.links = d));
  return fresh.then(L => post('/api/quests/link', {file, node, opt, action, questId, add, stamp:L.stamp}))
    .then(() => linksFetch().then(() => null),
      e => { linksFetch(); return qt('q_link_fail', linkWhy(String(e.message || ''))); });
}
function linkWhy(m){
  let j = {}; try { j = JSON.parse(m); } catch (x) {}
  if (j.error === 'stale' || /"stale"/.test(m)) return qt('link_stale');
  if (j.error === 'one_per_option') return qt('link_one');
  if (j.error === 'link_breaks') return qt('link_clash', j.why || '');
  return j.error ? j.error + (j.why ? ': ' + j.why : '') : m;
}

export const imagesLoad = () => api('/api/quests/images').then(d => { Q.imgs = d; return d; });
let rolesWait = false;
export function rolesLoad(){
  if (Q.roles || rolesWait) return;
  rolesWait = true;
  api('/api/quests/roles').then(d => { Q.roles = d.roles || []; }, () => { Q.roles = []; }).then(() => { rolesWait = false; });
}
