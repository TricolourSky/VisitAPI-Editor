import { ui } from '../../lib/prefs.svelte.js';
import { COMMON, MAIN_ST, S3, allS3, condOf, findQuest, findTrader, has, isRaid, langsOf, missing, ownerOf, questName, same } from './rules.js';
import { t } from './copy.js';

export const mapName = id => { const k = COMMON.find(m => same(m, id)); return k ? t('hnM_' + k) : id; };
export function mapsText(maps){
  const l = maps || [];
  return (allS3(l) ? [t('hnMaps3'), ...l.filter(m => !has(S3, m)).map(mapName)] : l.map(mapName)).join(' · ');
}
export function stName(all, s){
  const i = (all || []).indexOf(s);
  return i < 0 ? s : i < MAIN_ST ? t('hnSt' + i) : t('st' + i);
}
export const stText = (all, list) => (list || []).map(s => stName(all, s)).join(' / ');
export const langName = l => { const k = 'hnLn_' + String(l).toLowerCase(), v = t(k); return v === k ? String(l).toUpperCase() : v; };
export const langTag = l => same(l, 'ch') ? t('hnL_ch') : String(l).toUpperCase();
export const questWord = (bd, w) => questName(findQuest(bd.quests, w)) || String(w || '');
export const condName = c => c ? c.text || c.id : '';
export const condWord = (bd, id) => condName(condOf(ownerOf(bd.quests, id), id)) || String(id || '');
export const traderWordOf = (bd, w) => findTrader(bd.traders, w)?.name || String(w || '');

export function tagsOf(bd, h){
  const k = h.kind, tags = isRaid(k) ? [mapsText(h.maps)] : k === 'quest' ? [questWord(bd, h.quest), stText(bd.statuses, h.questStatus)]
    : k === 'done' ? [condWord(bd, h.condition)] : [traderWordOf(bd, h.trader), h.node ? '<' + h.node + '>' : ''];
  if (h.gate) tags.push(t('hnTagIf', questWord(bd, h.gate)));
  return tags.filter(Boolean);
}
export const onceTag = h => isRaid(h.kind) ? t(h.once ? 'hnOnce' : 'hnRaid') : t('hnSave');
export const langsTag = h => langsOf(h).map(langTag).join(' · ');

const n1 = v => String(Math.round(v * 10) / 10);
export function sayOf(bd, h){
  const miss = missing(h);
  if (miss.length) return [t('hnSayNeed', miss.map(f => t('hnF_' + f)).join(ui.lang === 'zh' ? '、' : ', ')), 'warn'];
  const k = h.kind, own = ownerOf(bd.quests, h.condition);
  const head = k === 'enter' ? t('hnSay_enter', mapsText(h.maps), h.delay > 0 ? t('hnSayWait', h.delay) : '')
    : k === 'place' ? t('hnSay_place', mapsText(h.maps), [h.x, h.y, h.z].map(n1).join(', '), h.radius)
    : k === 'quest' ? t('hnSay_quest', questWord(bd, h.quest), stText(bd.statuses, h.questStatus))
    : k === 'done' ? t('hnSay_done', questName(own) || '?', condWord(bd, h.condition))
    : t('hnSay_talk', traderWordOf(bd, h.trader), h.node);
  const gate = h.gate ? t('hnSayGate', questWord(bd, h.gate), stText(bd.statuses, h.gateStatus)) : '';
  return [t('hnSayEnd', head, gate, t(isRaid(k) ? (h.once ? 'hnSayOnce' : 'hnSayRaid') : 'hnSaySave')), 'ok'];
}
