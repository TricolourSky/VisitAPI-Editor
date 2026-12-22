import { askBox, sayBox, toast } from '../../lib/shell.svelte.js';
import { pickItem } from '../../shared/items/items.svelte.js';
import { Q, rowMenu, addMenu } from '../../shared/quest/index.js';

class Menu {
  at = $state(null);
  title = $state('');
  items = $state.raw([]);
  cur = $state(null);
  pick = $state.raw(null);
  adv = $state.raw(null);
}
export const M = new Menu();
export const menu = (at, title, items, cur, pick) => { Object.assign(M, {at, title, items, cur, pick, adv:null}); };
export const closeMenu = () => { M.at = null; M.adv = null; M.pick = null; };
export const toggle = (at, open) => { if (M.at === at) closeMenu(); else open(); };
export const ui = at => ({
  menu:(title, items, cur, pick) => menu(at, title, items, cur, pick),
  close:closeMenu,
  ask:(msg, value) => askBox(msg, value ?? ''),
  say:msg => sayBox(msg),
  toast:(msg, kind) => toast(msg, kind),
  pick:({title, one, whole}) => pickItem({title, zh:Q.lang === 'ch', pick:one, all:whole}),
  adv:rows => { Object.assign(M, {at, adv:rows, items:[], title:'', pick:null}); }
});
export const rowAt = (q, at, kind, i, grp) => toggle(at, () => rowMenu(ui(at), q, kind, i, grp));
export const addAt = (q, at, what) => toggle(at, () => addMenu(ui(at), q, what));
