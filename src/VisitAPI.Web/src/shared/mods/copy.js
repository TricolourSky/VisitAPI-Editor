import { tt } from '../../lib/i18n.js';

export const mt = tt({
  zh: {
    mr_title:'选一个服装·货架库',
    mr_found:'在你的 SPT 里找到 {0} 个模组带着 BOT 外观或商人货架，点一行就用它：',
    mr_none:'没找到带 BOT 外观或商人货架的模组。你可以直接填一个路径 —— 目录不存在会替你建出来，等于从零开一个新模组。',
    mr_own:'或者自己填一个模组的 db 目录：',
    mr_pick:'选目录',
    mr_bad:'这个路径用不了：{0}',
    mr_n_bots:'BOT {0} 份',
    mr_n_assort:'货架 {0} 份',
    mr_n_looks:'带服装/头/语音',
    mr_dirty:'有没保存的改动，换库会把它们丢掉。继续？',
    mr_go:'换库'
  },
  en: {
    mr_title:'Pick an outfit & goods folder',
    mr_found:'Found {0} mod(s) in your SPT with bot outfits or trader goods — click one to use it:',
    mr_none:'No mod with bot outfits or trader goods was found. You can type a path instead — a folder that does not exist yet will be created, which is how you start a brand-new mod.',
    mr_own:'Or type a mod’s db folder yourself:',
    mr_pick:'Pick folder',
    mr_bad:'That path cannot be used: {0}',
    mr_n_bots:'{0} bot file(s)',
    mr_n_assort:'{0} shelf file(s)',
    mr_n_looks:'has outfits/heads/voices',
    mr_dirty:'There are unsaved changes — switching libraries will discard them. Continue?',
    mr_go:'Switch'
  }
});
