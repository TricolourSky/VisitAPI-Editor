import { api } from '../../lib/api.js';
import { go } from '../../lib/shell.svelte.js';

const get = u => api(u).catch(() => null);
export async function readEnv(){
  let bkErr = null;
  const [ws, q, m, bk] = await Promise.all([get('/api/workspace'), get('/api/quests/roots'), get('/api/mods'),
    api('/api/backup').catch(e => { bkErr = e; return null; })]);
  return {ws:ws || {}, q:q || {}, m:m || {}, bk, bkErr};
}
export const rootsOf = env => ({ws:env.ws.ok ? env.ws.root : '', q:env.q.current || '', m:env.m.ok ? env.m.dir : ''});
export const qState = env => !env?.q?.current ? 'unset' : env.q.isPack ? 'ok' : 'nopack';
export const SET = {ws:() => go('quest'), q:() => go('quest'), m:() => go('cloth')};
