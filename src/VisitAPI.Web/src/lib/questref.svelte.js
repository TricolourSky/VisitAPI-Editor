import { Q, qname as nameOf, chapters } from '../shared/quest/index.js';
import { condLabel } from '../shared/quest/text.js';
import { api } from './api.js';

export const qref = {get lib(){ Q.rev; return Q.db; }};
export const qget = id => (Q.rev, Q.db?.ok ? Q.db.quests?.[id] ?? null : null);
export const qname = id => { const q = qget(id); return q ? nameOf(q) : ''; };
export const qlabel = id => qname(id) || (id ? '…' + String(id).slice(-4) : '');
export const qshort = id => { const n = qname(id); return n ? (n.length > 12 ? n.slice(0, 12) + '…' : n) : id ? '…' + String(id).slice(-4) : ''; };
/* 选项的 `done 目标`：任务库里哪条任务的完成条件是这个目标 —— 编译器同一个认法（QuestKinds.ObjectiveOwner：只看完成条件的顶层，
   id 不分大小写）。'' = 找不到；undefined = 还没有任务库（不下结论） */
export const doneOwner = cid => {
  if (Q.rev, !Q.db?.ok) return undefined;
  const id = String(cid || '').toLowerCase();
  for (const [qid, x] of Object.entries(Q.db.quests || {}))
    if ((x?.conditions?.AvailableForFinish || []).some(c => String(c?.id || '').toLowerCase() === id)) return qid;
  return '';
};
/* 这个目标的文字（任务页那一行的字），任务库里没有就是 id 的尾巴（选项卡、舞台上的小标签用） */
export const doneLabel = cid => {
  const q = doneOwner(cid), x = q ? qget(q) : null, id = String(cid || '').toLowerCase();
  const c = (x?.conditions?.AvailableForFinish || []).find(c => String(c?.id || '').toLowerCase() === id);
  return c ? condLabel(x, c.id) : '…' + String(cid || '').slice(-4);
};
export const qlist = trader => (Q.rev, Object.entries(Q.db?.ok ? Q.db.quests : {}))
  .sort((a, b) => (a[1].traderId === trader ? 0 : 1) - (b[1].traderId === trader ? 0 : 1));
/* 触发点卡：任务的分类，判法是编译器那一份（后台 ScriptQuests）—— {chapter, chapterTask, handIn, real, visit:[[目标id, 区域名]]}。
   读的是盘上的任务库：卡片每次打开重读一次，页面存过任务库之后也重读。读不动就留着上一份（一份都没有 = 还不知道） */
const qkinds = $state({map:null});
export const loadKinds = () => api('/api/dlg/questkinds').then(d => { if (d.ok) qkinds.map = d.quests; }).catch(() => {});
/* undefined = 不下结论：分类还没读到 / 读不动；不是 24 位 id（手填的别名、写错的）；抽屉里刚建、还没存的任务（分类读的是盘上的任务库，
   存完会重读）—— 这几种都不能当成「任务库里没有」（卡上会出假红）。null = 任务库里真没有这条（别的包的）：编译器当它有真目标、只在可提交时交 */
export const kindOf = id => {
  if (qkinds.map == null || !/^[0-9a-f]{24}$/i.test(String(id || ''))) return undefined;
  const k = qkinds.map[id] ?? qkinds.map[String(id).toLowerCase()];
  return k || (qget(id) || qget(String(id).toLowerCase()) ? undefined : null);
};
/* 一章（visitapi.chapter）：触发点卡「开始章节」的下拉，默认选第一章。就是 shared/quest 的 chapters()（游戏里的章节顺序，同服务端
   ChapterOrder），和抽屉、章节页一个顺序 */
export { chapters };
export function gateDead(id, s){
  const x = qget(id); if (!x) return '';
  const sa = [].concat(x.visitapi?.startAfter || []), auto = sa.length > 0 || x.visitapi?.autoStart === true;
  const pre = sa.concat((x.conditions?.AvailableForStart || []).filter(c => c.conditionType === 'Quest').map(c => String(c.target)));
  const aff = x.conditions?.AvailableForFinish || [];
  const inst = aff.length > 0 && aff.every(c => c.conditionType === 'Quest' && pre.includes(String(c.target)) && (c.status || []).includes(4));
  return (s || []).some(v => !(v === 1 && auto) && !(v === 2 && inst)) ? '' : (s || []).includes(2) && inst ? 'w_dead_inst' : 'w_dead_auto';
}
