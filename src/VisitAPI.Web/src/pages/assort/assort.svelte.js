import { api, post, tokUrl } from '../../lib/api.js';
import { confirmBox, sayBox, toast } from '../../lib/shell.svelte.js';
import { ui } from '../../lib/prefs.svelte.js';
import { qref } from '../../lib/questref.svelte.js';
import { IT, itemById } from '../../shared/items/items.svelte.js';
import { changedFiles, keyOf, roots, schemeOf } from './rules.js';
import { t } from './copy.js';

class Assort {
  bd = $state(null);
  cur = $state(null);
  sel = $state(null);
  only = $state(0);
  base = $state('');
  box = $state({});
  snap = $derived(this.bd?.ok ? JSON.stringify(this.bd.files) : '');
  dirty = $derived(!!this.bd?.ok && this.snap !== this.base);
  sc = $derived(this.bd?.ok && this.cur ? schemeOf(this.bd, this.cur) : null);
  tpls = $derived(Object.fromEntries((this.bd?.ok && this.bd.tpls || []).map(x => [x.id, x])));
  avBad = $state({});
  icoBad = $state({});
  was = {};
  saving = false;
}
export const as = new Assort();
let seq = 0;

export function nameOf(tpl, zh = ui.lang === 'zh'){
  const r = as.tpls[tpl] || itemById(tpl);
  return r ? (zh ? r.zh : r.en) || r.en || r.zh || tpl : tpl;
}
export const sizeOf = tpl => [as.tpls[tpl]?.w || 1, as.tpls[tpl]?.h || 1];
export const isBox = tpl => as.tpls[tpl]?.box ?? (as.box[tpl]?.stack?.length > 0);
export function iconOf(tpl){
  if (as.tpls[tpl]) return as.tpls[tpl].icon || '';
  const it = itemById(tpl);
  return (it && IT.data?.cats.find(c => c.id === it.cat)?.icon) || '';
}
export const itemOf = id => (as.sc?.items || []).find(x => x._id === id) || null;
export function traderName(id){
  const r = id && qref.lib?.traders?.find(x => x.id === id);
  return r ? (ui.lang === 'zh' ? r.zh : r.en) || r.en || r.zh || '' : '';
}
export const hbUrl = name => tokUrl('/hbimg', {name});
export const avUrl = id => tokUrl('/avimg', {id});

function mark(files){
  as.base = JSON.stringify(files);
  as.was = Object.fromEntries(Object.entries(files).map(([k, v]) => [k, JSON.stringify(v)]));
}
export async function load(){
  const my = ++seq;
  as.bd = null; as.box = {};
  let d;
  try { d = await api('/api/assort'); } catch (e){ d = {ok:false, error:String(e.message || e)}; }
  if (my !== seq) return;
  if (d.ok){
    const keys = (d.schemes || []).map(keyOf);
    if (!keys.includes(as.cur)){ as.cur = keys[0] || null; as.sel = null; }
    mark(d.files || {});
  }
  as.bd = d;
  fetchBoxes();
}
export const open = key => { as.cur = key; as.sel = null; fetchBoxes(); };
export function fetchBoxes(){
  const need = [...new Set(roots(as.sc).map(i => i._tpl))].filter(x => x && !(x in as.box));
  need.forEach(x => { as.box[x] = undefined;
    api('/api/assort/tpl?id=' + encodeURIComponent(x)).then(d => { as.box[x] = d.ok ? d : null; }, () => { as.box[x] = null; }); });
}

export async function save(force = false){
  document.activeElement?.blur?.();
  const bd = as.bd;
  if (!bd?.ok || as.saving || !as.dirty) return;
  const sent = JSON.parse(as.snap), files = changedFiles(bd.files, as.was);
  as.saving = true;
  try {
    const d = await post('/api/assort', {stamp:bd.stamp, force:force === true, files, baseFiles:JSON.parse(as.base || '{}')});
    if (as.bd !== bd) return;
    bd.stamp = d.stamp; bd.issues = d.issues;
    mark(sent);
    toast(t('saved'), 'ok');
  } catch (e){
    if (as.bd !== bd) return;
    const m = String(e.message || e); let j = null;
    try { j = JSON.parse(m); } catch (_){ }
    const err = j?.error || '';
    if (err === 'stale' || (!j && m.includes('stale'))){
      as.saving = false;
      if (await confirmBox(t('asStale'), {title:t('nav_assort')})) await save(true);
      return;
    }
    sayBox(saveWhy(j, m));
  } finally { as.saving = false; }
}
function saveWhy(j, m){
  const err = j?.error || '';
  if (err === 'bad_id') return t('asBadId', j.id || '');
  if (err === 'broken_file') return t('asBrokenFile', j.name || '');
  if (err === 'bad_name') return j.existing ? t('asCaseClash', j.name || '', j.existing) : t('asBadName', j.name || '');
  if (err === 'workspace_changed') return t('asLibChanged');
  if (err === 'no_mod_db') return t('asNoDb');
  return t('asSaveFail', j ? j.why || err || m : m);
}

export function foot(){
  const bd = as.bd, sc = as.sc;
  if (!bd?.ok || !sc) return '';
  const iss = bd.issues || [], err = iss.filter(x => x.level === 'err').length;
  const empty = roots(sc).filter(i => isBox(i._tpl) && !sc.items.some(k => k.parentId === i._id)).length;
  return t('asFoot', refFile(), roots(sc).length, empty, err, iss.length - err) + (as.dirty ? ' · ' + t('unsaved') : '');
}
const refFile = () => as.bd?.schemes?.find(s => keyOf(s) === as.cur)?.file || '';
