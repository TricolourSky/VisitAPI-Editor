import { tt } from '../../lib/i18n.js';
import { GUIDE } from './guide.js';

export const COLS = [
  ['hp_sec_dlg', ['g_intro', 'g_first', 'g_file', 'g_node', 'g_name', 'g_special', 'g_jump', 'g_act', 'g_trig', 'g_media', 'g_scene']],
  ['hp_sec_q', ['g_q_what', 'g_q_tabs', 'g_q_obj', 'g_q_link', 'g_q_vx', 'g_ch', 'g_restart', 'g_q_save', 'g_bot', 'g_shop', 'g_roots', 'g_back', 'g_hint', 'g_addon']]
];
export const ALL = COLS[0][1].length + COLS[1][1].length;
export const STOPS = ['open', 'stage', 'opts', 'route', 'iss', 'save'];

export const t = tt({
  zh: {
    ...GUIDE.zh,
    tour:'新手引导', gdStops:'站', gdFoot:'{0} 张卡 · 点标题展开或收起',
    gdTourD:'每一页第一次打开时都会带你走一遍，只带一次。点右边，所有页的引导都重新来过，先从对话页这六站开始。',
    tg_open:'打开剧本', tg_stage:'游戏里的样子', tg_opts:'选项通向下一节', tg_route:'整份剧本', tg_iss:'问题清单', tg_save:'保存'
  },
  en: {
    ...GUIDE.en,
    tour:'Tour', gdStops:'STOPS', gdFoot:'{0} cards · click a title to open or fold it',
    gdTourD:'Each page walks you through itself once, the first time you open it. Click on the right to make every page’s tour new again, starting with these six stops on the dialogue page.',
    tg_open:'Open a script', tg_stage:'What players see', tg_opts:'Options lead on', tg_route:'The whole script', tg_iss:'The problem list', tg_save:'Save'
  }
});
