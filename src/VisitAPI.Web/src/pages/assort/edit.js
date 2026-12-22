import { sayBox } from '../../lib/shell.svelte.js';
import { ui } from '../../lib/prefs.svelte.js';
import { pickItem } from '../../shared/items/items.svelte.js';
import { as, fetchBoxes, itemOf } from './assort.svelte.js';
import { RUB, chain, isCur, newId, toInt } from './rules.js';
import { t } from './copy.js';

export function setPrice(id, n){
  const sc = as.sc; if (!sc || !itemOf(id)) return;
  const c = Math.max(0, Number.isFinite(n) ? n : 0);
  const p = sc.barter_scheme?.[id]?.[0]?.[0];
  if (p){ if (p.count !== c) p.count = c; return; }
  sc.barter_scheme ??= {};
  sc.barter_scheme[id] = [[{count:c, _tpl:RUB}]];
}
export function setCur(id, tpl){
  const sc = as.sc; if (!sc || !itemOf(id) || !isCur(tpl)) return;
  const p = sc.barter_scheme?.[id]?.[0]?.[0];
  if (p){ p._tpl = tpl; return; }
  sc.barter_scheme ??= {};
  sc.barter_scheme[id] = [[{count:0, _tpl:tpl}]];
}
export function setLL(id, n){
  const sc = as.sc; if (!sc || !itemOf(id)) return;
  sc.loyal_level_items ??= {};
  sc.loyal_level_items[id] = Math.min(4, Math.max(1, Math.trunc(n) || 1));
}
export function setUnl(id, inf){
  const it = itemOf(id); if (!it || !!it.upd?.UnlimitedCount === inf) return;
  it.upd ??= {};
  it.upd.UnlimitedCount = inf;
  if (it.upd.StackObjectsCount == null) it.upd.StackObjectsCount = inf ? 9999999 : 1;
  if (!inf && it.upd.StackObjectsCount >= 9999999) it.upd.StackObjectsCount = 1;
}
export function setStock(id, n){
  const it = itemOf(id), v = toInt(n, 0); if (!it || it.upd?.StackObjectsCount === v) return;
  it.upd ??= {}; it.upd.StackObjectsCount = v;
}
export function setLimit(id, n){
  const it = itemOf(id); if (!it) return;
  const v = n == null ? 0 : toInt(n, 0);
  if (v <= 0){ if (it.upd){ delete it.upd.BuyRestrictionMax; delete it.upd.BuyRestrictionCurrent; } return; }
  if (it.upd?.BuyRestrictionMax === v) return;
  it.upd ??= {};
  it.upd.BuyRestrictionMax = v;
  it.upd.BuyRestrictionCurrent ??= 0;
}
export function setKid(id, n, cap){
  const it = itemOf(id); if (!it) return;
  const v = cap > 0 ? Math.min(cap, toInt(n, 1)) : toInt(n, 1);
  if (it.upd?.StackObjectsCount === v) return;
  it.upd ??= {}; it.upd.StackObjectsCount = v;
}
export function remove(id){
  const sc = as.sc; if (!sc) return;
  const dead = chain(sc, id);
  sc.items = (sc.items || []).filter(x => !dead.has(x._id));
  for (const d of dead){ delete sc.barter_scheme?.[d]; delete sc.loyal_level_items?.[d]; }
  if (as.sel === id) as.sel = null;
}
export function fill(id){
  const sc = as.sc, it = itemOf(id); if (!sc || !it) return;
  const slot = as.box[it._tpl]?.stack?.[0];
  if (!slot){ fetchBoxes(); return sayBox(t('asFillWait')); }
  const tpl = (slot.filter || [])[0]; if (!tpl) return;
  sc.items.push({_id:newId(), _tpl:tpl, parentId:id, slotId:slot.name, location:0, upd:{StackObjectsCount:slot.max || 1}});
}
export function swap(id, tpl){
  const sc = as.sc, it = itemOf(id); if (!sc || !it) return;
  const dead = chain(sc, id); dead.delete(id);
  sc.items = sc.items.filter(x => !dead.has(x._id));
  for (const d of dead){ delete sc.barter_scheme?.[d]; delete sc.loyal_level_items?.[d]; }
  it._tpl = tpl;
  delete as.box[tpl]; fetchBoxes();
}
export function add(tpl, price){
  const sc = as.sc; if (!sc) return;
  const id = newId();
  sc.items ??= [];
  sc.items.push({_id:id, _tpl:tpl, parentId:'hideout', slotId:'hideout', upd:{UnlimitedCount:true, StackObjectsCount:9999999}});
  sc.barter_scheme ??= {};
  sc.barter_scheme[id] = [[{count:Math.round(price) > 0 ? Math.round(price) : 1000, _tpl:RUB}]];
  sc.loyal_level_items ??= {};
  sc.loyal_level_items[id] = 1;
  as.sel = id;
  delete as.box[tpl]; fetchBoxes();
}
export const addPick = () => pickItem({title:t('asPickAdd'), zh:ui.lang === 'zh', pick:it => add(it.id, it.price)});
