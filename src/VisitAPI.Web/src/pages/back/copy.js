import { tt } from '../../lib/i18n.js';

export const t = tt({
  zh: {
    ckSub:'还 原 备 份',
    ckR1:'每次保存或删除前，编辑器都会把旧版留一份备份，只留最近一代。',
    ckR2:'还原＝把备份和现役文件对调——点错了再点一次就换回去。',
    ckR3:'标橙的现役文件已被删除，还原＝复活它（备份随之用掉）。',
    ckR4:'剧本一栏只列工作区顶层的 .dlg，子目录里的要自己去备份文件夹里找。剧本连同它的译文（.loc）一起备份、一起换回。',
    ckPath:'备份在 %LOCALAPPDATA%\\VisitAPI Editor\\‹游戏目录›\\backups 里，按原文件的完整路径分层（backups\\‹盘符›\\…），模组文件夹和游戏目录里都不留 .bak。',
    ckK_cloth:'服装修改', ckK_dlg:'对话编辑', ckK_quest:'任务编辑', ckK_assort:'商人售卖',
    ckNone:'没有备份', bk_nodir:'目录未设置，这一块还没启用',
    ckLive:'现役', ckGone:'现役已删', ckBak:'备份', ckSwapped:'对调前的现役',
    ckSwap:'⇄ 对调', ckRevive:'↺ 复活', ckYes:'确定', ckNo:'取消',
    ckAskSwap:'把「{0}」和它的备份对调？再点一次可以换回来。', ckAskRev:'复活「{0}」？它的备份会被用掉。',
    /* 剧本那张票是剧本 + 它的各份译文 */
    ckLocs:'带 {0} 份译文：{1}', ckLocsLive:'现役另有 {0}：还原时挪进备份',
    ckAskLocs:'剧本和它的 {0} 份译文（{1}）一起换回。', ckAskLive:'现役的 {0} 备份里没有，会一起挪进备份。',
    /* 复活（现役的剧本已删）：只把备份里有、现役没有的译文一起搬回，现役已有的译文留着不动 */
    ckLocsBack:'一起搬回 {0} 份译文：{1}', ckLocsStay:'现役已有 {0} 份译文：{1}，留着不动',
    ckAskBack:'把剧本搬回来，备份里的 {0} 份译文（{1}）一起搬回。', ckAskStay:'现役已有的 {0} 份译文（{1}）留着不动（可能和搬回来的剧本对不上，打开后核一下）。',
    /* 复活时备份里也有的语言：现役那份是被删的那份剧本的，比搬回来的剧本新一代，读进来可能错开 */
    ckLocsBoth:'现役还留着被删那份剧本的 {0}：可能和搬回来的剧本错开',
    ckAskBoth:'现役还留着 {0} 的译文（是被删掉那份剧本的），读进来可能会和搬回来的剧本错开；想让它们对上，先把现役的 {1} 挪出这个文件夹再点复活，备份里那份就会一起搬回来。',
    /* 这张票有文件被别的程序占着，读不动 */
    ckBusy:'这份被别的程序占着，关掉它再来',
    ckStSwap:'还原＝换回上一版', ckStGone:'现役已删，还原＝复活', ckStBack:'已对调 · 再点一次换回来',
    ckDirty:'当前改动还没保存，确定丢弃吗？', ckDone:'已还原：{0}',
    ckFoot:'{0} 份备份 · {1} 份的现役文件已删除',
    bk_fail:'还原失败：{0}',
    bk_swap_left:'没动：目录里有上次还原中途失败留下的 {0}——那是当时的现役文件本体。先决定它是留是删（改名或删掉），再来还原',
    bk_done_left:'已还原，但把原来的现役文件存成备份那一步没成：它还留在现役文件旁边的 {0} 里，不要了可以删掉',
    /* 这次中途失败、又没能全部放回去（不是上次留下的 .swap，所以不说「没动」） */
    bk_fail_left:'还原失败，也没能全部放回原处：{1} 留在了中途（.swap 在现役文件旁边，.bak 在备份文件夹里），里面是当时的文件本体。先决定它们是留是删（改名或删掉），再来还原。原因：{0}',
    ckChanged:'这份备份在列出来之后又变过了。列表已经重新读过，看一眼再点一次。',
    ckLoadFail:'备份列表没读出来：{0}'
  },
  en: {
    ckSub:'B A C K U P S',
    ckR1:'Before every save or delete the editor keeps the old copy as a backup — the latest one only.',
    ckR2:'Restoring swaps the backup with the live file — clicked the wrong one? Restore again to swap back.',
    ckR3:'Orange tickets mean the live file was deleted; restoring revives it (and uses up the backup).',
    ckR4:'The dialogue rack lists only .dlg files at the top of the workspace; for ones in subfolders look in the backup folder yourself. A script is backed up and swapped back together with its translations (.loc).',
    ckPath:'Backups live in %LOCALAPPDATA%\\VisitAPI Editor\\‹game folder›\\backups, laid out by each file’s full path (backups\\‹drive›\\…); no .bak files are left in your mod or game folders.',
    ckK_cloth:'Outfits', ckK_dlg:'Dialogue', ckK_quest:'Quests', ckK_assort:'Trader goods',
    ckNone:'No backups', bk_nodir:'Folder not set — this section is not active',
    ckLive:'LIVE', ckGone:'DELETED', ckBak:'BACKUP', ckSwapped:'the live file before the swap',
    ckSwap:'⇄ Swap', ckRevive:'↺ Revive', ckYes:'OK', ckNo:'Cancel',
    ckAskSwap:'Swap “{0}” with its backup? Restore again to swap back.', ckAskRev:'Revive “{0}”? Its backup will be used up.',
    ckLocs:'with {0} translation(s): {1}', ckLocsLive:'live also has {0}: a restore moves it into the backup',
    ckAskLocs:' The script and its {0} translation(s) ({1}) come back together.', ckAskLive:' The live {0} has no backup and goes into the backup.',
    ckLocsBack:'brings back {0} translation(s): {1}', ckLocsStay:'live already has {0} translation(s): {1}, left as they are',
    ckAskBack:' The script comes back, and with it the {0} translation(s) in the backup ({1}).', ckAskStay:' The {0} translation(s) already live ({1}) are left as they are (they may not match the script that comes back — check them once it is open).',
    ckLocsBoth:'the live {0} still hold the deleted script’s translations: they may read in shifted',
    ckAskBoth:' The live folder still holds the {0} translations (they belong to the deleted script), which may read in shifted against the script that comes back; to have them match, move the live {1} out of this folder before you revive, and the backed-up ones come back with it.',
    ckBusy:'Another program is holding this one open — close it and come back',
    ckStSwap:'Restore = swap back', ckStGone:'Deleted — restore revives', ckStBack:'Swapped · restore again to swap back',
    ckDirty:'You have unsaved changes. Discard them?', ckDone:'Restored: {0}',
    ckFoot:'{0} backups · {1} with the live file deleted',
    bk_fail:'Restore failed: {0}',
    bk_swap_left:'Nothing changed: the folder still holds {0} from a restore that failed halfway — that is the live file from back then. Decide what to do with it (rename or delete), then restore again',
    bk_done_left:'Restored, but keeping the previous live file as the backup failed: it is left as {0} next to the live file; delete it if you don’t need it',
    bk_fail_left:'Restore failed, and not everything could be put back: {1} were left halfway (a .swap sits next to the live file, a .bak in the backup folder) — they hold the files from back then. Decide what to do with them (rename or delete), then restore again. Reason: {0}',
    ckChanged:'This backup changed after the list was read. The list has been read again; have a look and click once more.',
    ckLoadFail:'Could not read the backup list: {0}'
  }
});
