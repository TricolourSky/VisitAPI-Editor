import { api, post, errText } from '../../lib/api.js';
import { acts, go, shell, confirmBox } from '../../lib/shell.svelte.js';
import { dlg, closeDoc, saveDlg, loadAssets } from '../../lib/dialogue.svelte.js';
import { buildNow } from '../../lib/build.svelte.js';
import { Q, setRoot, libMoved, onLibMoved, load as loadQuests, save as saveQuests, qt } from '../quest/index.js';
import { libSwitchAsk } from '../../pages/quest/page.svelte.js';
import { modTo, switchLib as modElsewhere } from '../mods/modlib.svelte.js';
import { pt } from './copy.js';

export const PK = $state({pack:null, mod:null, open:'', ask:null, form:null, err:'', busy:false, gen:0, bad:{pack:'', mod:''}});

export const esc = s => String(s ?? '').replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
export const samePath = (a, b) => !!a && !!b && String(a).replace(/[\\/]+$/, '').toLowerCase() === String(b).replace(/[\\/]+$/, '').toLowerCase();

export const packsLoad = () => api('/api/packs').then(d => { PK.pack = d; PK.bad.pack = ''; }, e => { PK.bad.pack = errText(e); });
export const modsLoad = () => api('/api/mods').then(d => { PK.mod = d; PK.bad.mod = ''; }, e => { PK.bad.mod = errText(e); });

export function plateOf(kind){
  const bad = PK.bad[kind];
  if (kind === 'mod'){ const c = PK.mod?.cur; return {small:pt('ml_small'), code:'MODLIB', name:c?.mod || '', path:c?.path || '', wait:!PK.mod && !bad, bad}; }
  const d = PK.pack, old = !!d?.cur && !d.pack;
  return {small:pt(old ? 'pk_small_db' : 'pk_small'), code:old ? '' : 'PACK', name:d?.name || '', path:d?.cur || '', wait:!d && !bad, bad};
}

export const toggleCard = kind => PK.open === kind ? closeCard() : openCard(kind);
export function openCard(kind){
  Object.assign(PK, {open:kind, ask:null, form:null, err:''});
  if (kind === 'pack') dlg.picking = false;
  (kind === 'pack' ? packsLoad : modsLoad)();
}
export const closeCard = () => { Object.assign(PK, {open:'', ask:null, form:null, err:''}); };

export function rowsOf(kind){
  if (kind === 'pack') return PK.pack?.packs || [];
  const m = PK.mod, found = (m?.found || []).map(f => ({...f, name:f.mod, cur:samePath(f.path, m.dir)}));
  if (m?.cur && !found.some(f => f.cur)) found.unshift({...m.cur, name:m.cur.mod, cur:true});
  return found.sort((a, b) => b.cur - a.cur);
}
export function rowWhat(kind, r){
  const p = kind === 'pack' ? [r.quests && pt('pk_nq', r.quests), r.scripts && pt('pk_ns', r.scripts)]
    : [r.bots && pt('ml_nb', r.bots), r.assorts && pt('ml_na', r.assorts)];
  if (r.bad) p.push(pt('pk_nbad', r.bad));
  return p.filter(Boolean).join(' · ') || pt('pk_empty');
}
export function barOf(kind){
  const eft = (kind === 'pack' ? PK.pack?.eft : PK.mod?.eft) || '';
  const full = kind === 'pack' ? PK.pack?.dir || '' : eft ? eft + '\\SPT_Runtime\\user\\mods' : '';
  const tail = eft && full.toLowerCase().startsWith(eft.toLowerCase() + '\\') ? '…' + full.slice(eft.length) : full;
  return {full, short:tail ? tail.replace(/\\?$/, '\\') : ''};
}

const scriptTag = () => esc(String(dlg.path || '').split('/').pop().slice(0, 8)) + '…';
function dirtyOf(kind){
  if (kind === 'mod') return [acts.cloth?.dirty?.() && pt('ml_w_cloth'), acts.assort?.dirty?.() && pt('ml_w_assort')].filter(Boolean);
  return [dlg.dirty && pt('pk_w_dlg', scriptTag()), Q.dirty && pt('pk_w_quest'), acts.hint?.dirty?.() && pt('pk_w_hint')].filter(Boolean);
}
export const askText = a => pt(a.what.length > 1 ? 'pk_askN' : 'pk_ask', a.what.join(pt('pk_and')), esc(a.to.name));
const plain = s => s.replace(/<[^>]+>/g, '').replace(/&lt;/g, '<').replace(/&gt;/g, '>').replace(/&amp;/g, '&');
export async function rootLeaveAsk(path){
  const what = samePath(path, PK.pack?.cur) ? [] : dirtyOf('pack').map(plain);
  if (!what.length) return true;
  return confirmBox(pt(what.length > 1 ? 'pk_root_askN' : 'pk_root_ask', what.join(pt('pk_and'))), {ok:pt('pk_ask_drop'), cancel:qt('q_root_cancel')});
}

export function pickRow(kind, r){
  if (r.cur || PK.busy) return;
  PK.err = '';
  goOrAsk(kind, {path:r.path, name:r.name});
}
function goOrAsk(kind, to){
  const what = dirtyOf(kind);
  if (what.length) PK.ask = {kind, to, what};
  else switchTo(kind, to);
}
export async function askSave(){
  const a = PK.ask; if (!a || PK.busy) return;
  PK.busy = true; PK.err = '';
  let failed = '';
  try { failed = await (a.kind === 'mod' ? saveMods() : savePacks()); } finally { PK.busy = false; }
  if (failed) PK.err = pt('pk_save_fail', failed);
  else await switchTo(a.kind, a.to);
}
export const askDrop = () => { const a = PK.ask; if (a && !PK.busy) switchTo(a.kind, a.to); };
export const askNo = () => { PK.ask = null; };

async function savePacks(){
  if (dlg.dirty && !await saveDlg()) return pt('pk_w_dlg', scriptTag());
  if (Q.dirty && await saveQuests()) return pt('pk_w_quest');
  if (acts.hint?.dirty?.()){ await acts.hint.save(); if (acts.hint.dirty()) return pt('pk_w_hint'); }
  await buildNow();
  return '';
}
async function saveMods(){
  for (const [p, k] of [['cloth', 'ml_w_cloth'], ['assort', 'ml_w_assort']])
    if (acts[p]?.dirty?.()){ await acts[p].save(); if (acts[p].dirty()) return pt(k); }
  return '';
}

async function switchTo(kind, to){
  PK.busy = true;
  try {
    const why = kind === 'mod' ? await modTo(to.path) : to.create ? await packMake(to.name) : await setRoot(to.path);
    if (why){ if (to.create && PK.form) PK.form.err = why; else PK.err = esc(why); PK.ask = null; return; }
    closeCard();
  } finally { PK.busy = false; }
}
function packMoved(path){
  if (samePath(path, PK.pack?.cur)) return void packsLoad();
  closeDoc();
  if (shell.page === 'dlg') dlg.picking = true;
  api('/api/workspace').then(w => { dlg.ws = w; }, () => {});
  loadAssets();
  acts.hint?.reload?.();
  PK.gen++;
  packsLoad();
}
onLibMoved(packMoved);

export const formOpen = () => { PK.form = {name:'', err:''}; PK.ask = null; PK.err = ''; };
export const formNo = () => { PK.form = null; PK.ask = null; };
export function formGo(){
  const f = PK.form; if (!f || PK.busy) return;
  const name = f.name.trim(), why = nameBad(name, rowsOf('pack'));
  f.err = why ? pt('pk_bad_' + why, name) : '';
  if (!why) goOrAsk('pack', {create:true, name});
}
export function nameBad(n, rows){
  if (!n) return 'empty';
  if (/[\\/:*?"<>|\u0000-\u001f]/.test(n)) return 'char';
  if (n === '.' || n === '..' || n.endsWith('.')) return 'dots';
  if (/^(con|prn|aux|nul|com[1-9]|lpt[1-9])$/i.test(n.split('.')[0].trimEnd())) return 'reserved';
  return rows.some(r => !r.other && String(r.name).toLowerCase() === n.toLowerCase()) ? 'exists' : '';
}
async function packMake(name){
  try { const r = await post('/api/packs/new', {name}); libMoved(r?.dir || ''); return null; }
  catch (e){
    let j = null; try { j = JSON.parse(String(e.message)); } catch (x) {}
    return j?.why ? pt('pk_bad_' + j.why, name) : qt('q_root_bad', String(e.message).slice(0, 120));
  }
}

export async function elsewhere(kind){
  closeCard();
  if (kind === 'mod') return modElsewhere();
  go('quest');
  await loadQuests();
  if (Q.db?.ok) await libSwitchAsk();
}
