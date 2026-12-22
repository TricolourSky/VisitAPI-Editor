import { Q, chapters, makeChapter, deleteQuest, qname, subConds, isChap, chaptersOf, touch, qt, dig, qafter, qafterName, qtimedIn,
  hoursOf } from '../../shared/quest/index.js';
import { pickItem } from '../../shared/items/items.svelte.js';
import { dlg, saveDlg } from '../../lib/dialogue.svelte.js';
import { go, toast, confirmBox } from '../../lib/shell.svelte.js';
import { ui as prefs } from '../../lib/prefs.svelte.js';
import { ui, closeMenu } from '../quest/menu.svelte.js';
import { P, newQuest, saveLibAndBuild } from '../quest/page.svelte.js';
import { t } from './copy.js';

export const C = $state({st:1, step:null, split:null, flowTop:null, chk:false});
export const curChap = () => { const L = chapters(); return L.includes(Q.chap) ? Q.chap : L[0] || null; };
export const pickChap = id => { Q.chap = id; C.step = null; closeMenu(); };
export const cui = at => ({...ui(at), open:id => goQuest(id),
  pick:({title, one, whole}) => pickItem({title, zh:prefs.lang === 'zh', pick:one, all:whole})});
export function goQuest(id, sheet = 'card'){ Q.cur = id; P.sheet = sheet; closeMenu(); go('quest'); }
export function whenChip(s, ch){
  const tm = qtimedIn(s, ch), auto = dig(s, 'visitapi.autoStart') === true, after = qafter(s);
  const when = after ? t('q_ch_after', qafterName(s)) : auto ? t('q_ch_auto') + (tm ? t('q_ch_wait', hoursOf(tm.availableAfter)) : '')
    : tm ? t('q_ch_timed', hoursOf(tm.availableAfter)) : t('q_ch_manual');
  return {when, on:!!(after || auto || tm)};
}

export const newChapter = at => newQuest(at, id => {
  const q = Q.db.quests[id]; makeChapter(q); q.QuestName = qt('ch_new_name');
  for (const L of ['ch', 'en']) (Q.db.locales[L] ??= {})[q.name] = qt('ch_new_name');
  touch(); pickChap(id);
}, true);
export async function delChapter(){
  const id = curChap(); if (!id) return;
  const nm = qname(Q.db.quests[id]);
  if (!await confirmBox(t('czDelAsk', nm))) return;
  const [, n] = deleteQuest(id);
  pickChap(null); toast(qt('q_del_done', nm, n), 'ok');
}

export const chDlgFile = ch => (ch?.traderId || '') + '.dlg';
export const chDlgOpen = ch => !!(ch?.traderId && dlg.doc && !dlg.conv && String(dlg.path).toLowerCase().endsWith(chDlgFile(ch).toLowerCase()));
export const chAddon = ch => !!ch?.traderId && ((Q.db?.traders || []).some(x => x.id === ch.traderId && x.source === 'spt') || (chDlgOpen(ch) && !!dlg.doc.addon));

export const chIssues = () => { Q.rev; const ids = new Set(chapters().flatMap(c => [c, ...subConds(Q.db.quests[c]).map(s => s.target)]));
  return (Q.db.issues || []).filter(e => ids.has(e.questId)); };
export const issueChap = id => { if (!Q.db.quests[id]) return; pickChap(isChap(Q.db.quests[id]) ? id : chaptersOf(id)[0] || curChap()); };

export async function chapSave(){
  const ch = Q.db?.ok ? Q.db.quests[curChap()] : null;
  if (ch && chDlgOpen(ch) && dlg.dirty && !await saveDlg()) return;
  await saveLibAndBuild();
}
