import { tick } from 'svelte';
import { api, post } from '../../lib/api.js';
import { confirmBox, sayBox, toast } from '../../lib/shell.svelte.js';
import { build, buildNow, buildState } from '../../lib/build.svelte.js';
import { blank, missing, plain } from './rules.js';
import { t } from './copy.js';

class Hints {
  bd = $state(null);
  sel = $state(null);
  base = $state('');
  tried = $state(false);
  why = $state('');
  snap = $derived(this.bd?.ok ? plain(this.bd.files) : '');
  dirty = $derived(!!this.bd?.ok && this.snap !== this.base);
  rows = $derived(this.of('hint'));
  bad = $derived(this.of('bad'));
  cur = $derived(this.rows.find(r => r.b._k === this.sel) || null);
  was = {};
  saving = false;
  of(type){ return this.bd?.ok ? this.bd.files.flatMap(f => f.blocks.filter(b => b.type === type).map(b => ({file:f.name, b}))) : []; }
}
export const hs = new Hints();
let seq = 0, keys = 0;

const parse = e => { try { return JSON.parse(String(e.message || '')); } catch { return null; } };
const read = () => api('/api/hints').catch(e => ({ok:false, error:parse(e)?.error || String(e.message || e)}));
const where = () => { const c = hs.cur; return c ? {file:c.file, i:hs.rows.filter(r => r.file === c.file).findIndex(r => r.b._k === c.b._k)} : null; };

function take(d, at){
  if (d.ok){
    for (const f of d.files) for (const b of f.blocks) b._k = ++keys;
    hs.base = plain(d.files);
    hs.was = Object.fromEntries(d.files.map(f => [f.name, plain(f.blocks)]));
    hs.tried = false; hs.why = '';
  }
  hs.bd = d;
  const rows = hs.rows, same = at ? rows.filter(r => r.file === at.file)[at.i] : null;
  hs.sel = (same || rows[0])?.b._k ?? null;
}
export async function load(quiet = false){
  if (quiet && hs.saving) return;
  const my = ++seq, at = where();
  if (!quiet) hs.bd = null;
  let d = await read();
  if (d.error === 'stale') d = await read();
  if (my !== seq || (quiet && hs.saving)) return;
  const bd = hs.bd;
  if (quiet && bd?.ok && hs.dirty){ if (d.ok && d.dir === bd.dir) Object.assign(bd, {quests:d.quests, traders:d.traders, isPack:d.isPack}); return; }
  take(d, at);
}

export const need = (h, f) => hs.tried && missing(h).includes(f);
export const fileLabel = bd => bd.files.length > 1 ? 'hints\\*.hints × ' + bd.files.length : 'hints\\' + (bd.files[0]?.name || bd.pack + '.hints');

export function add(kind){
  const bd = hs.bd; if (!bd?.ok) return;
  if (!bd.files.length) bd.files.push({name:bd.pack + '.hints', blocks:[]});
  const k = ++keys;
  bd.files[0].blocks.push({type:'hint', raw:[], line:0, hint:blank(kind), _k:k});
  hs.sel = k;
  tick().then(() => document.querySelector('.hn-side [data-f="title"]')?.focus());
}
function drop(k){
  const bd = hs.bd, f = bd.files.find(x => x.blocks.some(b => b._k === k)); if (!f) return;
  f.blocks = f.blocks.filter(b => b._k !== k);
  if (!f.blocks.length && !(f.name in hs.was)) bd.files = bd.files.filter(x => x.name !== f.name);
  if (hs.sel === k) hs.sel = null;
}
export async function remove(r, ask){ if (await confirmBox(ask)) drop(r.b._k); }

export async function save(force = false){
  document.activeElement?.blur?.();
  const bd = hs.bd;
  if (!bd?.ok || hs.saving || !hs.dirty) return;
  const gap = hs.rows.find(r => missing(r.b.hint).length);
  if (gap){ hs.sel = gap.b._k; hs.tried = true; toast(t('hnNeed', missing(gap.b.hint).map(f => t('hnF_' + f)).join(' · ')), 'bad'); return; }
  const files = Object.fromEntries(bd.files.filter(f => plain(f.blocks) !== hs.was[f.name]).map(f => [f.name, JSON.parse(plain(f.blocks))]));
  const at = where();
  hs.saving = true; hs.why = '';
  try {
    const d = await post('/api/hints', {stamp:bd.stamp, force:force === true, files});
    if (hs.bd !== bd) return;
    take(d, at);
    toast(t('saved'), 'ok');
    buildNow();
  } catch (e){
    if (hs.bd !== bd) return;
    const j = parse(e), m = String(e.message || e);
    if (j?.error === 'stale'){ hs.saving = false; return staleAsk(); }
    if (j?.error === 'bad_hint') return refused(bd, j);
    if (j?.error === 'workspace_changed'){ hs.saving = false; return libChanged(); }
    sayBox(j?.error === 'bad_name' ? t('hnBadName', j.name || '') : j?.error === 'no_quest_db' ? t('hnNoDb') : t('hnSaveFail', j ? j.why || j.error || m : m));
  } finally { hs.saving = false; }
}
async function libChanged(){ if (await confirmBox(t('hnLibChanged'), {title:t('nav_hint'), ok:t('hnReload')})) load(); }
function refused(bd, j){
  const f = bd.files.find(x => x.name === j.name), why = String(j.why || '');
  const hit = f?.blocks.find(b => b.type === 'hint' && why.startsWith(b.hint.title + ': '));
  if (hit) hs.sel = hit._k;
  hs.why = t('hnBadHint', j.name || '', why);
  toast(hs.why, 'bad');
}
async function staleAsk(){
  if (await confirmBox(t('hnStale'), {title:t('nav_hint'), ok:t('hnForce'), cancel:t('hnLater')})) return save(true);
  if (await confirmBox(t('hnReloadAsk'), {title:t('nav_hint'), ok:t('hnReload')})) load();
}

const SYM = {ok:'✓', warn:'✓', bad:'✗', fail:'✗', skip:'—'};
export function foot(){
  const bd = hs.bd; if (!bd?.ok) return '';
  const st = buildState(build.last);
  return [t('hnFoot', fileLabel(bd), hs.rows.length), hs.bad.length ? t('hnFootBad', hs.bad.length) : '', t(hs.dirty ? 'unsaved' : 'saved'),
    build.running ? t('hnBuilding') : st ? t('hnBuilt', SYM[st], build.at) : ''].filter(Boolean).join(' · ');
}
