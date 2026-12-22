import { post } from '../../lib/api.js';
import { acts, confirmBox, sayBox, toast } from '../../lib/shell.svelte.js';
import { dlg, openFile } from '../../lib/dialogue.svelte.js';
import { buildNow } from '../../lib/build.svelte.js';
import { qref } from '../../lib/questref.svelte.js';
import { Q, reload as reloadQuests } from '../../shared/quest/index.js';
import { modLib } from '../../shared/mods/modlib.svelte.js';
import { t } from './copy.js';

const AREAS = {
  bot:{rack:'cloth', root:'mod', dir:r => r.m && r.m + '\\CustomBotLoadouts', hold:['cloth']},
  dlg:{rack:'dlg', root:'root', dir:r => r.ws, hold:['quest', 'chapter'], build:true},
  quest:{rack:'quest', root:'quest', dir:r => r.q && r.q + '\\quests', hold:['quest', 'chapter'], lib:true, build:true},
  locale:{rack:'quest', root:'quest', dir:r => r.q && r.q + '\\locales', hold:['quest', 'chapter'], lib:true, build:true},
  hint:{rack:'quest', root:'quest', dir:r => r.q && r.q + '\\hints', hold:['hint'], build:true},
  assort:{rack:'assort', root:'mod', dir:r => r.m, hold:['assort']},
  scheme:{rack:'assort', root:'mod', dir:r => r.m && r.m + '\\CustomAssortSchemes', hold:['assort']}
};
export const RACKS = [...new Set(Object.values(AREAS).map(x => x.rack))].map(k => {
  const areas = Object.keys(AREAS).filter(a => AREAS[a].rack === k);
  return {k, areas, root:AREAS[areas[0]].root};
});
export const liveDir = (area, roots) => AREAS[area].dir(roots);
export const live = e => e.name.slice(0, -4);
const same = (a, b) => a.toLowerCase() === b.toLowerCase();

export function mayRestore(e){
  const A = AREAS[e.area];
  const dirty = e.area === 'dlg' ? dlg.dirty && same(dlg.path, live(e)) : (A.lib && Q.dirty) || A.hold.some(p => acts[p]?.dirty?.());
  return dirty ? confirmBox(t('ckDirty')) : Promise.resolve(true);
}

export async function restore(e){
  const name = live(e);
  try {
    const d = await post('/api/backup/restore', {area:e.area, name:e.name, stamp:e.stamp}) || {};
    reread(e.area, name);
    if (d.leftover) sayBox(t('bk_done_left', d.leftover)); else toast(t('ckDone', name), 'ok');
    if (AREAS[e.area].build) buildNow();
    return d;
  } catch (err){
    sayBox(failWhy(String(err.message || '')));
    return null;
  }
}
function failWhy(m){
  let j = null; try { j = JSON.parse(m); } catch { }
  if (j?.error === 'swap_leftover') return t('bk_swap_left', j.name || '');
  if (j?.error === 'backup_changed' || (!j && /backup_changed/.test(m))) return t('ckChanged');
  const why = j ? j.why || j.error || m : m;
  return j?.leftover ? t('bk_fail_left', why, j.leftover) : t('bk_fail', why);
}

const langOf = n => (/\.([^.\\/]+)\.loc(?:\.bak)?$/i.exec(n) || [])[1] || n;
export function locsOf(e){
  if (e.area !== 'dlg') return null;
  const lc = l => l.toLowerCase(), langs = (e.locs || []).map(langOf), bak = new Set(langs.map(lc));
  const live = new Set((e.locsLive || []).map(n => lc(langOf(n)))), bothFiles = (e.locsLive || []).filter(n => bak.has(lc(langOf(n))));
  return {langs, liveOnly:(e.locsLiveOnly || []).map(langOf), back:langs.filter(l => !live.has(lc(l))), both:bothFiles.map(langOf), bothFiles};
}
export function locLines(e){
  const L = locsOf(e), n = (k, a) => a.length ? [t(k, a.length, a.join(' · '))] : [];
  if (!L) return [];
  return e.live ? [...n('ckLocs', L.langs), ...(L.liveOnly.length ? [t('ckLocsLive', L.liveOnly.join(' · '))] : [])]
    : [...n('ckLocsBack', L.back), ...n('ckLocsStay', L.liveOnly), ...(L.both.length ? [t('ckLocsBoth', L.both.join(' · '))] : [])];
}
export function askText(e){
  const L = locsOf(e), add = (k, a) => a.length ? t(k, a.length, a.join(' · ')) : '';
  const s = t(e.live ? 'ckAskSwap' : 'ckAskRev', live(e));
  if (!L) return s;
  if (!e.live) return s + add('ckAskBack', L.back) + add('ckAskStay', L.liveOnly) + (L.both.length ? t('ckAskBoth', L.both.join(' · '), L.bothFiles.join(' · ')) : '');
  return s + add('ckAskLocs', L.langs) + (L.liveOnly.length ? t('ckAskLive', L.liveOnly.join(' · ')) : '');
}

function reread(area, name){
  AREAS[area].hold.forEach(p => acts[p]?.reload?.(area, name));
  if (area === 'bot') modLib.bots++;
  else if (area === 'assort' || area === 'scheme') modLib.assort++;
  if ((area === 'quest' || area === 'locale') && qref.lib) reloadQuests();
  if (area === 'dlg' && dlg.doc && same(dlg.path, name)){ dlg.saved = dlg.snap; openFile(dlg.path, dlg.cur).catch(() => {}); }
}
