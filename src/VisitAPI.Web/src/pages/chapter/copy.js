import { pageCopy } from '../../shared/quest/copy.js';

const PAGE = {
  zh: {
    czChap:'CHAPTER · 章节', czIcon:'图标\n100×100', czNamePh:'章节名',
    czDescPh:'章节描述：剧情页上名字下面那一段…', czItemsNone:'还没有相关物品。目标里的物品不会自动出现在这里，要显示就加上。',
    czSubs:'子任务', czChk:'校验', czDel:'✕ 删除这一章', czDelAsk:'删除「{0}」这一章吗？章节任务本身会被删，子任务不动。', czToQuest:'⇢ 任务页',
    czFoot:'章节 {0} · 子任务 {1} · 问题 {2}', czIssueN:'{0} 处问题',
    czPreview:'PREVIEW · 只改样子不改数据', czFlowSub:'任务流程', czFit:'归位', czNoSub:'还没有子任务，这里就空着', czNoChap:'没有章节',
    czDlgHint:'本章碰到的节点亮着 · 点一下去对话页的那一屏 · 滚轮缩放', czSubHint:'按前置深度分列 · 点卡片去任务页 · 滚轮缩放',
    czDragV:'拖动改编辑栏宽度', czDragH:'拖动改上下两块的高度'
  },
  en: {
    czChap:'CHAPTER', czIcon:'Icon\n100×100', czNamePh:'Chapter name',
    czDescPh:'Chapter description: the lines under its name on the story page…', czItemsNone:'No related items yet. Items in objectives don’t show up here by themselves; add them to show them.',
    czSubs:'Sub-quests', czChk:'CHECKS', czDel:'✕ Delete chapter', czDelAsk:'Delete the chapter “{0}”? The chapter quest itself goes; its sub-quests stay.', czToQuest:'⇢ Quest page',
    czFoot:'Chapters {0} · sub-quests {1} · issues {2}', czIssueN:'{0} issue(s)',
    czPreview:'PREVIEW · LOOK ONLY', czFlowSub:'Sub-quest flow', czFit:'Fit', czNoSub:'No sub-quests yet, so nothing to draw', czNoChap:'No chapter',
    czDlgHint:'Nodes this chapter touches are lit · click one to open it on the dialogue page · wheel to zoom', czSubHint:'Columns by prerequisite depth · click a card to open it on the quest page · wheel to zoom',
    czDragV:'Drag to resize the editor', czDragH:'Drag to resize the two panes'
  }
};
export const { t } = pageCopy(PAGE);
