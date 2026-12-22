export const PAGES = ['about', 'cloth', 'dlg', 'chapter', 'quest', 'hint', 'assort', 'back', 'help'];
export const PAGE_EN = {about:'ABOUT', cloth:'OUTFITS', dlg:'DIALOGUE', chapter:'CHAPTERS', quest:'QUESTS', hint:'HINTS', assort:'ASSORT', back:'BACKUPS', help:'GUIDE', set:'SETTINGS'};
export const pad2 = n => String(n).padStart(2, '0');
export const secNo = p => p === 'set' ? '//' : pad2(PAGES.indexOf(p) + 1);
