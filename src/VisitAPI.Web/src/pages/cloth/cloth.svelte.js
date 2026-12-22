import { api, post, tokUrl } from '../../lib/api.js';
import { confirmBox, sayBox, toast } from '../../lib/shell.svelte.js';
import { BPARTS, BW, btype } from './rules.js';
import { changedFiles } from '../assort/rules.js';
import { t } from './copy.js';

class Cloth {
  bd = $state(null);
  cur = $state(null);
  tab = $state('body');
  q = $state('');
  base = $state('');
  snap = $derived(this.bd?.ok ? JSON.stringify(this.bd.files) : '');
  dirty = $derived(!!this.bd?.ok && this.snap !== this.base);
  file = $derived(this.bd?.ok && this.cur ? this.bd.files[this.cur] || null : null);
  wear = $derived(this.bd?.ok ? this.bd.wear || [] : []);
  was = {};
  saving = false;
}
export const cloth = new Cloth();
const defs = {};
let seq = 0;

export const lookUrl = id => tokUrl('/look', {id});

function mark(files){
  cloth.base = JSON.stringify(files);
  cloth.was = Object.fromEntries(Object.entries(files).map(([k, v]) => [k, JSON.stringify(v)]));
}
export async function load(){
  const my = ++seq;
  cloth.bd = null;
  let d;
  try { d = await api('/api/bots'); } catch (e){ d = {ok:false, error:String(e.message || e)}; }
  if (my !== seq) return;
  if (d.ok){ if (!cloth.cur || !d.files?.[cloth.cur]) cloth.cur = Object.keys(d.files || {})[0] || null; mark(d.files || {}); }
  cloth.bd = d;
}

function setPart(k, dict, f = cloth.file){
  if (!BPARTS.includes(k) || !f) return;
  f.appearance = f.appearance || {};
  f.appearance[k] = dict;
}
export function put(k, key){
  const w = cloth.wear.find(x => x.key === key);
  if (w?.parts?.[k]) setPart(k, {[w.parts[k]]:BW});
}
export function putAll(key){
  const w = cloth.wear.find(x => x.key === key);
  if (w) for (const [k, id] of Object.entries(w.parts)) setPart(k, {[id]:BW});
}
export async function back(k){
  const f = cloth.file, ty = btype(cloth.cur);
  if (!defs[ty]){
    const d = await api('/api/bots/default?type=' + encodeURIComponent(ty)).catch(e => ({error:e.message}));
    if (!d?.ok) return sayBox(d?.error === 'no_spt_data' ? t('frRestoreNoSpt') : t('frRestoreFail', ty, String(d?.error || '')));
    defs[ty] = d.appearance || {};
  }
  setPart(k, {...(defs[ty][k] || {})}, f);
}
export function addBot(name){
  cloth.bd.files[name + '.json'] = {appearance:{}};
  cloth.cur = name + '.json';
}

export async function save(force = false){
  document.activeElement?.blur?.();
  const bd = cloth.bd;
  if (!bd?.ok || cloth.saving || !cloth.dirty) return;
  const sent = JSON.parse(cloth.snap);
  cloth.saving = true;
  try {
    const d = await post('/api/bots', {stamp:bd.stamp, force:force === true, files:changedFiles(bd.files, cloth.was), baseFiles:JSON.parse(cloth.base || '{}')});
    if (cloth.bd !== bd) return;
    bd.stamp = d.stamp; bd.issues = d.issues;
    for (const k of Object.keys(sent)) if (!(d.files || []).includes(k)){
      if (JSON.stringify(bd.files[k]) === JSON.stringify(sent[k])) delete bd.files[k];
      delete sent[k];
    }
    if (cloth.cur && !bd.files[cloth.cur]) cloth.cur = Object.keys(bd.files)[0] || null;
    mark(sent);
    toast(t('saved'), 'ok');
  } catch (e){
    if (cloth.bd !== bd) return;
    if (String(e.message || '').includes('stale')){
      cloth.saving = false;
      if (await confirmBox(t('frStale'), {title:t('nav_cloth')})) await save(true);
      return;
    }
    sayBox(t('frSaveFail', String(e.message || e).slice(0, 80)));
  } finally { cloth.saving = false; }
}

export function foot(){
  const bd = cloth.bd;
  if (!bd?.ok) return '';
  const iss = bd.issues || [], err = iss.filter(x => x.level === 'err').length;
  return t('frFoot', Object.keys(bd.files || {}).length, (bd.wear || []).length, err, iss.length - err) + (cloth.dirty ? ' · ' + t('unsaved') : '');
}
