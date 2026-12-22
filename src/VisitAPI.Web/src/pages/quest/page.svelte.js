import { Q, reload, save, linksLoad, switchLib, createQuest, newFileName, deleteQuest, qname, traderItems, qt, isChap }
  from '../../shared/quest/index.js';
import { openFile, select, dlg } from '../../lib/dialogue.svelte.js';
import { buildNow } from '../../lib/build.svelte.js';
import { acts, go, toast, confirmBox, askBox } from '../../lib/shell.svelte.js';
import { menu, closeMenu } from './menu.svelte.js';
import { t } from './copy.js';

export const P = $state({sheet:'card', mail:'successMessageText', chain:false, split:null, mailH:null, slip:false});
export const pick = id => { Q.cur = id; closeMenu(); };

export function newQuest(at, after, chapter = false){
  const taken = new Set(chapter ? Object.keys(Q.db.owner).filter(id => isChap(Q.db.quests[id])).map(id => Q.db.owner[id]) : []);
  const files = [...new Set(Object.values(Q.db.owner))].filter(f => !taken.has(f)).sort();
  menu(at, t(chapter ? 'q_m_file_ch' : 'q_m_file'), [...files.map(f => ({a:f, n:f})), {a:'__new', n:t('q_m_newfile')}], null, async f => {
    closeMenu();
    if (f === '__new'){
      const v = newFileName(await askBox(t('q_ask_file'), 'my_quests.json'));
      if (!v) return;
      if (v.bad) return toast(t('q_name_conflict', v.bad), 'bad');
      f = v.ok;
    }
    menu(at, t('q_m_newtrader'), traderItems(), Q.db.quests[Q.cur]?.traderId, tid => {
      closeMenu(); const id = createQuest(f, tid, !!after);
      if (after) after(id); else P.sheet = 'card';
    });
  });
}
export async function delQuest(){
  if (!Q.cur) return;
  const nm = qname(Q.db.quests[Q.cur]);
  if (!await confirmBox(t('q_del_ask', nm))) return;
  const [, n] = deleteQuest(Q.cur);
  closeMenu(); toast(t('q_del_done', nm, n), 'ok');
}
export async function reloadAsk(){
  if (Q.dirty && !await confirmBox(t('q_confirm_reload'))) return;
  closeMenu(); reload();
}

export async function saveLibAndBuild(){
  const was = Q.dirty, why = await save();
  if (why){ if (why !== qt('q_stale_ask')) toast(why, 'bad'); }
  else if (was && Q.said) toast(qt(Q.said), 'ok');
  if (!why) buildNow();
}
export async function libSwitchAsk(back = true){
  if (!Q.db?.ok) return;
  if (Q.dirty && !await confirmBox(qt('q_root_dirty'))) return;
  closeMenu(); switchLib(back);
}
export const libReload = area => { closeMenu(); return area === 'dlg' ? linksLoad() : reload(); };
export async function goNode(file, node){
  go('dlg');
  try { await openFile(file); select(node); } catch (e){ toast(e.message, 'bad'); }
}
export async function dlgSync(file){
  if (!dlg.doc || String(dlg.path).toLowerCase() !== String(file).toLowerCase()) return;
  if (acts.dlg?.dirty?.() && !await confirmBox(t('woDlgAsk'), {ok:t('woDlgOpen'), danger:false})) return;
  const at = dlg.cur;
  openFile(dlg.path).then(() => select(at), () => {});
}
