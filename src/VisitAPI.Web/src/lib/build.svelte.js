import { api } from './api.js';
import { toast } from './shell.svelte.js';
import { t } from './i18n.js';

export const build = $state({last:null, at:'', running:false});

const strip = s => String(s).replace(/^(?:第 \d+ 行：|Line \d+: )/, '');
function groups(list){
  const m = new Map();
  for (const n of list || []){ const k = strip(n.text); if (m.has(k)) m.get(k).n++; else m.set(k, {first:n, n:1}); }
  return [...m.values()];
}
export const buildErrors = r => (r?.scripts || []).reduce((n, s) => n + (s.errors || []).length, 0);
const noAddon = r => (r?.scripts || []).filter(s => s.noAddon);
const extras = r => (r?.notes || []).length + (r?.hintNotes || []).length + noAddon(r).length;
export const buildWarnings = r => (r?.scripts || []).reduce((n, s) => n + groups(s.warnings).length, 0) + extras(r);
export const buildState = r => !r ? '' : r.skipped ? 'skip' : r.failed ? 'fail' : !r.ok ? 'bad' : buildWarnings(r) ? 'warn' : 'ok';
const isMine = (s, path) => s.file.toLowerCase() === String(path || '').split('/').pop().toLowerCase();
export function buildWarnSplit(r, path){
  let mine = extras(r), others = 0;
  for (const s of r?.scripts || []){ const n = groups(s.warnings).length; if (isMine(s, path)) mine += n; else others += n; }
  return {mine, others};
}

let again = null;
/* 编译在跑，或者有补编在排队：编辑器窗口关之前等它（App.svelte 挂成 window.__vapiBusy，EditorWindow.OnClosing 问），
   网页模式（--browser）里离开页面前也问；顶栏「保存」上写「编译中」（不挡点击）。保存写完盘就回来、编译不等，所以关窗要单独问这一样 */
export const buildBusy = () => build.running || !!again;
export function buildNow(){
  if (!build.running) return runBuild();
  if (!again){ let done; again = {wait:new Promise(r => { done = r; }), done}; }
  return again.wait;
}
async function runBuild(){
  build.running = true;
  let r;
  try { r = await buildOnce(); } finally { build.running = false; }
  if (again){ const next = again; again = null; next.done(runBuild()); }
  return r;
}
async function buildOnce(){
  try {
    const r = await api('/api/build', {method:'POST'});
    build.last = r; build.at = new Date().toTimeString().slice(0, 5);
    const s = buildState(r);
    if (s === 'skip') toast(t('b_skip_' + r.skipped), '');
    else if (s === 'fail') toast(t('b_io', r.failed), 'bad');
    else if (s === 'bad') toast(t('b_bad', buildErrors(r)), 'bad');
    else toast(t(s === 'warn' ? 'b_warn' : 'b_ok', r.scripts.length, r.pack, buildWarnings(r)), s === 'ok' ? 'ok' : '');
    return r;
  } catch (e){
    build.last = {failed:String(e.message || e)}; build.at = new Date().toTimeString().slice(0, 5);
    toast(t('b_io', String(e.message || e)), 'bad');
    return build.last;
  }
}

export function buildIssues(path){
  const r = build.last; if (!r?.scripts) return [];
  const out = [];
  for (const s of r.scripts){
    const mine = isMine(s, path);
    const go = n => mine ? (n.trig != null ? {trig:n.trig} : n.node ? {node:n.node} : null) : null;
    const where = n => n.node ? `<${n.node}>` : n.trig != null ? `trigger ${n.trig + 1}` : '';
    s.errors.forEach(n => out.push({cat:'build', where:mine ? where(n) : s.file, msg:n.text, go:go(n)}));
    if (mine) groups(s.warnings).forEach(g => out.push({cat:'buildw', where:where(g.first), msg:g.n > 1 ? strip(g.first.text) + t('b_times', g.n) : g.first.text, go:go(g.first)}));
  }
  (r.notes || []).forEach(m => out.push({cat:'buildw', where:'npc', msg:m, go:null}));
  (r.hintNotes || []).forEach(m => out.push({cat:'buildw', where:'hints', msg:m, go:null}));
  noAddon(r).forEach(s => out.push({cat:'buildw', where:s.file, msg:['b_noaddon'], go:null}));
  return out;
}
