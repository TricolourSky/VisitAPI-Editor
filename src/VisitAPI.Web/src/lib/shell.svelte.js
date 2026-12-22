import { ui, setPref } from './prefs.svelte.js';

export const acts = $state({});
export const shell = $state({page:'dlg', toasts:[], dialog:null, boot:0, wipe:null});
export function skinTo(sk){
  if (ui.skin === sk) return;
  if (!ui.motion){ setPref('skin', sk); return; }
  shell.wipe = sk;
  setTimeout(() => setPref('skin', sk), 380);
  setTimeout(() => { shell.wipe = null; }, 950);
}
export const go = p => { shell.page = p; };
export const tour = $state({want:null});
export const startTour = (kind = 'dlg') => { tour.want = kind; go(kind); };

let seq = 0;
/* ms：留多久（默认 2.8 秒）。关窗时等编译那一句（App.svelte __vapiClosing）要一直挂着，到窗口真关；回这条的号，untoast 能提前收掉 */
export function toast(msg, kind = '', ms = 2800){
  const id = ++seq;
  shell.toasts.push({id, msg, kind});
  setTimeout(() => untoast(id), ms);
  return id;
}
/* 提前收掉一条（编完了窗口却没关：等的时候作者又改了东西、选了不关 —— 「编完自动关」不能还挂着） */
export const untoast = id => { shell.toasts = shell.toasts.filter(x => x.id !== id); };
const dialog = o => new Promise(done => { shell.dialog = {...o, done:v => { shell.dialog = null; done(v); }}; });
export const confirmBox = (msg, o = {}) => dialog({...o, msg, danger:o.danger ?? true}).then(v => v === true);
export const askBox = (msg, value = '', o = {}) => dialog({...o, msg, input:value});
export const sayBox = (msg, o = {}) => dialog({...o, msg, noCancel:true});
