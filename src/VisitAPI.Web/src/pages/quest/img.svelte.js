import { Q, imagesLoad, touch, put, del } from '../../shared/quest/index.js';
import { shell } from '../../lib/shell.svelte.js';

export const GP = $state({open:false, at:'', field:'image', cat:'spt', q:'', err:'', id:null});
let first = true;
export function openImg(field = 'image', id = Q.cur){
  Object.assign(GP, {open:true, at:shell.page, field, q:'', err:'', id});
  imagesLoad().then(d => { if (first){ first = false; GP.cat = (d.mod?.files || []).length && !(d.spt?.files || []).length ? 'mod' : 'spt'; } },
    e => { if (!Q.imgs) GP.err = String(e.message); });
}
export const closeImg = () => { GP.open = false; };
export const questImageRef = f => '/files/quest/' + (f.includes('/') ? f : 'icon/' + f);
export function imgSet(v){
  const q = Q.db?.quests?.[GP.id];
  if (q){
    if (GP.field === 'image') q.image = v;
    else if (v) put(q, GP.field, v); else del(q, GP.field);
    touch();
  }
  closeImg();
}
