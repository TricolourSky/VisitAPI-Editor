import { acts } from '../lib/shell.svelte.js';

export const anyDirty = () => Object.values(acts).some(a => a?.dirty?.());
export const PAGE_LOAD = {
  about: () => import('./about/About.svelte'),
  cloth: () => import('./cloth/Cloth.svelte'),
  dlg: () => import('../dialogue/Dialogue.svelte'),
  chapter: () => import('./chapter/Chapter.svelte'),
  quest: () => import('./quest/Quest.svelte'),
  hint: () => import('./hint/Hint.svelte'),
  assort: () => import('./assort/Assort.svelte'),
  back: () => import('./back/Back.svelte'),
  help: () => import('./help/Help.svelte'),
  set: () => import('../Settings.svelte'),
};
