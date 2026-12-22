import { api } from '../../lib/api.js';
import { shell } from '../../lib/shell.svelte.js';

export const IT = $state({data:null, err:''});
let wait = null;
export function itemsLoad(){
  if (IT.data) return Promise.resolve(IT.data);
  return wait ??= api('/api/quests/items').then(d => {
    IT.data = {cats:d.cats || [], items:d.items || [], byId:Object.fromEntries((d.items || []).map(x => [x.id, x]))};
    return IT.data;
  }, e => { IT.err = String(e.message); wait = null; return null; });
}
export const itemById = id => IT.data?.byId[id] ?? null;

export const IPGROUPS = [
  {id:'__dogtags', zh:'狗牌（原版任务用的 58 种，两个阵营都有）', en:'Dogtags (the 58 stock quests use, both factions)', ids:[
    '59f32bb586f774757e1e8442', '59f32c3b86f77472a31742f0', '5b9b9020e7ef6f5716480215', '6662e9aca7e0b43baa3d5f74', '6662e9cda7e0b43baa3d5f76', '6662e9f37fa79a6d83730fa0', '6662ea05f6259762c56f3189', '675dc9d37ae1a8792107ca96',
    '675dcb0545b1a2d108011b2b', '6764202ae307804338014c1a', '6764207f2fa5e32733055c4a', '68418091b5b0c9e4c60f0e7a', '684180bc51bf8645f7067bc8', '684180ee9b6d80d840042e8a', '684181208d035f60230f63f9', '68df9908972cf1e1ec07256a',
    '68df991142e96f583d042b8a', '68df991dbeba86572e097ceb', '68df9927a38a5e37d80df6c9', '68df99975d4e135b130392ca', '68df99a614ca2428b2017cd8', '68df99b2f716906506098308', '68df99c05d4e135b130392cc', '68f0f60a121d878a2303eedb',
    '68f0f63c645c14a02104142a', '68f0f64f183146ea530330aa', '68f0f662859ebec8d501b76a', '68f153aa7da590b6df0515da', '68f15cf222c8979ee308f495', '68f15dbab2b53abd200b9378', '68f15e26f1aa7e100a0ca208', '68f15e53103c5d9d4f022c78',
    '68fb41120760c7891606613c', '68fb412b0760c7891606613e', '68fb4143a854bc7ae80fad3e', '68fb4157b280c103230e3b3c', '6a3548e72a963bcdd8098649', '6a3549435288a3fe6e085224', '6a354a077e4ccdbe95005266', '6a354a30652075cf460944c6',
    '6a354a6240e6797a930312e5', '6a354a6f8d465a55c70065c8', '6a354a7e6632508bd10476d8', '6a354a9a9cd7a91b45027a89', '6a354aa56632508bd10476dc', '6a354abe73339990030ca469', '6aa2d537cfc9b36b300da067', '6aa2d55e0b4e81daf20cd212',
    '6aa2d585cfc9b36b300da06a', '6aa2d5af0b4e81daf20cd215', '6aa2d5d3667ebebca605d8f6', '6aa2d5ee11d6c6361804dd57', '6ab2d6031c7d617b290dd2b0', '6ab2d68819b981e6870f35d3', '6ab60a252bc101093f05029f', '6ab60a4d5c0779ba1e0aabad',
    '6ab60a57615ae75bdd0e39ce', '6ab60a62d60e0dec3e04ff2c']},
  {id:'__bear', zh:'BEAR 狗牌（原版那 58 种里的 29 种）', en:'BEAR dogtags (29 of those 58 stock ones)', ids:[
    '59f32bb586f774757e1e8442', '6662e9aca7e0b43baa3d5f74', '6662e9cda7e0b43baa3d5f76', '675dc9d37ae1a8792107ca96', '675dcb0545b1a2d108011b2b', '684180bc51bf8645f7067bc8', '684181208d035f60230f63f9', '68df9908972cf1e1ec07256a',
    '68df991142e96f583d042b8a', '68df991dbeba86572e097ceb', '68df9927a38a5e37d80df6c9', '68f0f60a121d878a2303eedb', '68f0f63c645c14a02104142a', '68f153aa7da590b6df0515da', '68f15cf222c8979ee308f495', '68f15e26f1aa7e100a0ca208',
    '68fb41120760c7891606613c', '68fb412b0760c7891606613e', '6a3549435288a3fe6e085224', '6a354a30652075cf460944c6', '6a354a9a9cd7a91b45027a89', '6a354aa56632508bd10476dc', '6a354abe73339990030ca469', '6aa2d537cfc9b36b300da067',
    '6aa2d55e0b4e81daf20cd212', '6aa2d585cfc9b36b300da06a', '6aa2d5af0b4e81daf20cd215', '6aa2d5d3667ebebca605d8f6', '6aa2d5ee11d6c6361804dd57']},
  {id:'__usec', zh:'USEC 狗牌（原版那 58 种里的 29 种）', en:'USEC dogtags (29 of those 58 stock ones)', ids:[
    '59f32c3b86f77472a31742f0', '5b9b9020e7ef6f5716480215', '6662e9f37fa79a6d83730fa0', '6662ea05f6259762c56f3189', '6764202ae307804338014c1a', '6764207f2fa5e32733055c4a', '68418091b5b0c9e4c60f0e7a', '684180ee9b6d80d840042e8a',
    '68df99975d4e135b130392ca', '68df99a614ca2428b2017cd8', '68df99b2f716906506098308', '68df99c05d4e135b130392cc', '68f0f64f183146ea530330aa', '68f0f662859ebec8d501b76a', '68f15dbab2b53abd200b9378', '68f15e53103c5d9d4f022c78',
    '68fb4143a854bc7ae80fad3e', '68fb4157b280c103230e3b3c', '6a3548e72a963bcdd8098649', '6a354a077e4ccdbe95005266', '6a354a6240e6797a930312e5', '6a354a6f8d465a55c70065c8', '6a354a7e6632508bd10476d8', '6ab2d6031c7d617b290dd2b0',
    '6ab2d68819b981e6870f35d3', '6ab60a252bc101093f05029f', '6ab60a4d5c0779ba1e0aabad', '6ab60a57615ae75bdd0e39ce', '6ab60a62d60e0dec3e04ff2c']}];

export const IP = $state({open:false, at:'', title:'', zh:true, cat:'', q:'', pick:null, all:null});
export function pickItem({title = '', zh = true, pick = null, all = null} = {}){
  Object.assign(IP, {open:true, at:shell.page, title, zh, cat:'', q:'', pick, all});
  itemsLoad();
}
export const closeItems = () => { Object.assign(IP, {open:false, pick:null, all:null}); };
export function dragCard(e, card, place){
  if (e.target.closest('input,button')) return;
  const box = card.offsetParent.getBoundingClientRect(), r = card.getBoundingClientRect(), dx = e.clientX - r.left, dy = e.clientY - r.top;
  const move = ev => place({x:Math.max(140 - r.width, Math.min(box.width - 140, ev.clientX - box.left - dx)), y:Math.max(0, Math.min(box.height - 44, ev.clientY - box.top - dy))});
  const up = () => { removeEventListener('pointermove', move); removeEventListener('pointerup', up); };
  addEventListener('pointermove', move); addEventListener('pointerup', up);
}
