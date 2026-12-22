import { pageCopy } from '../../shared/quest/copy.js';

const PAGE = {
  zh: {
    woLib:'任务库', woNew:'＋ 新建', woDel:'✕ 删除', woChain:'⛓ 只看这条链', woInspect:'校验',
    woType:'类型', woStamp:'只走对话',
    woM_successN:'完成任务时寄来的那封信。这个任务库在 VisitAPI 服务端下面，空着也能存；普通 SPT 任务库里它必须写。',
    woFoot:'quests · {0} 条 · 错误 {1} · 警告 {2}', qm_more:'查看细节', q_img_loading:'读取图片…', woErr:'这条任务有错误',
    woDlgAsk:'对话页开着这份剧本，还有没保存的改动。挂接已经写进文件了，要在对话页重新打开它吗？不重开的话，在对话页保存会把这条挂接盖回去。',
    woDlgOpen:'重新打开',
    woFit:'归位', woHint:'拖卡片右边的孔到另一张卡上 = 前置 · 滚轮缩放 · 按住空白拖动', woPeek:'点开看哪条任务有问题',
    woDragV:'拖动改编辑栏宽度', woDragH:'拖动改邮件面板高度'
  },
  en: {
    woLib:'QUEST LIBRARY', woNew:'+ New', woDel:'✕ Delete', woChain:'⛓ This chain only', woInspect:'INSPECTION',
    woType:'Type', woStamp:'DIALOG ONLY',
    woM_successN:'The letter that arrives when the quest is done. This library sits under the VisitAPI server, so it may stay empty; a plain SPT library needs it.',
    woFoot:'quests · {0} · {1} errors · {2} warnings', qm_more:'Details', q_img_loading:'Loading images…', woErr:'This quest has errors',
    woDlgAsk:'The dialogue page has this script open with unsaved changes. The link is already in the file; reopen it on the dialogue page? If not, saving there writes the link away again.',
    woDlgOpen:'Reopen',
    woFit:'Fit', woHint:'Drag a card’s eyelet onto another card = prerequisite · wheel to zoom · drag the blank to pan', woPeek:'Open to see which quest has a problem',
    woDragV:'Drag to resize the editor', woDragH:'Drag to resize the mail pane'
  }
};
export const { t, has } = pageCopy(PAGE);
const esc = s => String(s ?? '').replace(/[&<>"]/g, c => ({'&':'&amp;', '<':'&lt;', '>':'&gt;', '"':'&quot;'}[c]));
export const th = (k, ...a) => t(k, ...a.map(esc));
