import { Q } from './store.svelte.js';
import { qt } from './copy.js';

export const linksFor = id => (Q.links?.links || []).filter(l => l.questId === id);
export const trigsFor = id => (Q.links?.triggers || []).filter(t => t.questId === id || t.accept === id || t.finish === id || t.fail === id);
export const trigAct = (t, id) => t.accept === id ? qt('q_trig_accept') : t.finish === id ? qt('q_trig_finish') : t.fail === id ? qt('q_trig_fail')
  : t.questId === id ? qt('q_when_status', t.status) : '';
export const nativeFor = id => (Q.links?.native?.links || []).filter(l => l.questId === id);
export const hasDlg = id => linksFor(id).length > 0 || trigsFor(id).length > 0 || nativeFor(id).length > 0;
export const LINK_GROUPS = [
  {acts:['accept'], n:'q_sec_accept', tip:'q_hint_accept', code:'ACCEPT'},
  {acts:['complete', 'handover'], n:'q_sec_complete', tip:'q_hint_complete', code:'HAND-IN'},
  {acts:['setstatus'], n:'q_sec_setstatus', tip:'q_hint_setstatus', code:'STATUS'},
];
