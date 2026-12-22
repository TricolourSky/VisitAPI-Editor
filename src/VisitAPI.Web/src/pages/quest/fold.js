import { prefGet, prefSet } from '../../lib/prefs.svelte.js';

const KEEPS = /^[a-z][a-z0-9._-]{0,40}$/, mem = {};
export const foldGet = k => { const key = 'fold.q.' + k, v = key in mem ? mem[key] : prefGet(key); return v == null || v === '' ? null : v === '1'; };
export function foldSet(k, open){
  const key = 'fold.q.' + k, v = open ? '1' : '0';
  mem[key] = v;
  if (KEEPS.test(key)) prefSet(key, v);
}
