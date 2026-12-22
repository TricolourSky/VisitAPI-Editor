import { post } from './api.js';

const P = window.PREFS || {};
const sys = (navigator.language || '').toLowerCase().startsWith('zh') ? 'zh' : 'en';
export const ui = $state({
  skin: P['next.skin'] === 'crimson' ? 'crimson' : 'azure',
  lang: P.lang === 'zh' || P.lang === 'en' ? P.lang : sys,
  motion: P['next.motion'] !== 'off'
});
const KEY = {skin:'next.skin', lang:'lang', motion:'next.motion'};

const apply = () => { const h = document.documentElement; h.dataset.skin = ui.skin; h.lang = ui.lang === 'en' ? 'en' : 'zh-CN'; };
apply();

const send = (key, value) => post('/api/pref', {key, value}).catch(() => {});
export function setPref(k, v){
  if (ui[k] === v) return;
  ui[k] = v; apply();
  send(KEY[k], k === 'motion' ? (v ? 'on' : 'off') : v);
}
export const prefGet = k => P[k] ?? null;
export function prefSet(k, v){ v = v == null ? '' : String(v); if ((P[k] ?? '') === v) return; P[k] = v; send(k, v); }
