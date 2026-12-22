import { mount, unmount } from 'svelte';
import ModPicker from './ModPicker.svelte';
import { api, post } from '../../lib/api.js';
import { acts, confirmBox, sayBox } from '../../lib/shell.svelte.js';
import { mt } from './copy.js';

export { mt };
export const modLib = $state({gen:0, bots:0, assort:0});
export const needPick = d => !!d && d.ok === false && d.need === 'pick';
const EDITORS = ['cloth', 'assort'];
let busy = false;

const ask = d => new Promise(done => {
  let gone = false;
  const inst = mount(ModPicker, {target:document.querySelector('.win') || document.body,
    props:{d, done:v => { if (gone) return; gone = true; queueMicrotask(() => unmount(inst)); done(v); }}});
});

export async function pickLib(d){
  if (busy) return;
  busy = true;
  try {
    const chosen = await ask(d || {});
    if (!chosen) return;
    if (EDITORS.some(p => acts[p]?.dirty?.()) && !await confirmBox(mt('mr_dirty'), {title:mt('mr_title'), ok:mt('mr_go')})) return;
    const why = await modTo(chosen);
    if (why) await sayBox(why);
  } finally { busy = false; }
}
export const switchLib = () => api('/api/mods').then(pickLib, e => sayBox(String(e.message || e)));
export async function modTo(path){
  const r = await post('/api/mods', {path}).catch(() => null);
  if (!r?.ok) return mt('mr_bad', path);
  modLib.gen++;
  return '';
}
