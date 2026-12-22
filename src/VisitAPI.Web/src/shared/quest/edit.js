import { Q, touch } from './store.svelte.js';
import { qt } from './copy.js';
import { dig, put, del, NEWID, qname, qsetLocSync, condKeys, allConds, dropLoc, unlinkCondition } from './text.js';
import { condBase, chainUp, qedgesUp, qafterL, isChap, normFin, addSub, subPick, keepEnd } from './chain.js';

export const QTYPES = ['PickUp', 'Elimination', 'Discover', 'Completion', 'Exploration', 'Levelling', 'Experience', 'Standing', 'Loyalty', 'Merchant', 'Skill', 'Multi', 'WeaponAssembly'];
export const OBJ_KINDS = ['VisitPlace', 'HandoverItem', 'FindItem', 'Kills', 'ExitStatus', 'TransitionLocation', 'Skill', 'HideoutArea', 'Quest'];
export const REW_KINDS = ['Experience', 'Money', 'Item', 'TraderStanding'];
export const GATE_KINDS = ['Quest', 'Level', 'Skill', 'TraderStanding', 'HideoutArea'];
export const KPARTS = ['Head', 'Chest', 'Stomach', 'LeftArm', 'RightArm', 'LeftLeg', 'RightLeg'];
const ADV = {
  CounterCreator:[['oneSessionOnly', 'bool', 'q_adv_once'], ['completeInSeconds', 'num', 'q_adv_secs']],
  HandoverItem:[['onlyFoundInRaid', 'bool', 'q_adv_fir'], ['dogtagLevel', 'num', 'q_adv_dogtag'], ['minDurability', 'num', 'q_adv_dmin'], ['maxDurability', 'num', 'q_adv_dmax']],
  FindItem:[['onlyFoundInRaid', 'bool', 'q_adv_fir'], ['countInRaid', 'bool', 'q_adv_cir'], ['minDurability', 'num', 'q_adv_dmin'], ['maxDurability', 'num', 'q_adv_dmax']],
  VisitPlace:[['target', 'zone', 'q_adv_zone']],
  LeaveItemAtLocation:[['zoneId', 'zone', 'q_adv_zone'], ['plantTime', 'num', 'q_adv_plant'], ['onlyFoundInRaid', 'bool', 'q_adv_fir']],
  PlaceBeacon:[['zoneId', 'zone', 'q_adv_zone'], ['plantTime', 'num', 'q_adv_plant']],
  Kills:[['distance.compareMethod', 'cmp', 'q_adv_distcmp'], ['distance.value', 'num', 'q_adv_dist'], ['daytime.from', 'num', 'q_adv_from'], ['daytime.to', 'num', 'q_adv_to'],
    ['savageRole', 'roles', 'q_adv_roles'], ['bodyPart', 'parts', 'q_adv_parts'], ['weapon', 'items', 'q_adv_weap']],
  Quest:[['availableAfter', 'num', 'q_adv_after']],
  HideoutArea:[['compareMethod', 'cmp', 'q_adv_cmp']],
};
export const advOf = (row, inner) => [[row, ADV[row.conditionType]], inner && inner !== row ? [inner, ADV[inner.conditionType]] : null].filter(x => x && x[1]);

export const counter = inner => ({conditionType:'CounterCreator', ...condBase(), value:1, counter:{id:NEWID(), conditions:[inner]}});
const newZone = () => 'zone_' + NEWID().slice(0, 10);
const otherQuest = id => Object.keys(Q.db.quests).find(x => x !== id && !chainUp(x, qedgesUp).has(id)) || '';
export const itemLine = (k, it) => Q.lang === 'ch' ? (k === 'HandoverItem' ? '上交 ' : '在战局中找到 ') + it.zh : (k === 'HandoverItem' ? 'Hand over ' : 'Find in raid: ') + it.en;

export function addObjective(k, q){
  const L = ((q.conditions ??= {}).AvailableForFinish ??= []);
  const c = {...condBase(), index:L.length};
  if (k === 'Kills') L.push({...counter({conditionType:'Kills', id:NEWID(), target:'Savage', value:1}), id:c.id, index:c.index, value:5});
  else if (k === 'ExitStatus') L.push({...counter({conditionType:'ExitStatus', id:NEWID(), status:['Survived', 'Transit']}), id:c.id, index:c.index});
  else if (k === 'TransitionLocation') L.push({...counter({conditionType:'TransitionLocation', id:NEWID(), target:['any']}), id:c.id, index:c.index});
  else if (k === 'VisitPlace') L.push({...counter({conditionType:'VisitPlace', id:NEWID(), target:newZone(), value:1}), id:c.id, index:c.index});
  else if (k === 'Skill') L.push({conditionType:'Skill', ...c, target:'Endurance', value:3});
  else if (k === 'Quest') L.push({conditionType:'Quest', ...c, target:isChap(q) ? subPick(q)[0]?.a || '' : otherQuest(q._id), status:[4], value:1});   /* 章节：挑还不在这一章里的 */
  else if (k === 'HideoutArea') L.push({conditionType:'HideoutArea', ...c, areaType:11, compareMethod:'>=', value:1});
  touch();
}
export function addItemObjective(k, q, ids, nm){
  const L = ((q.conditions ??= {}).AvailableForFinish ??= []), c = {...condBase(), index:L.length};
  L.push({conditionType:k, ...c, target:ids, value:1, onlyFoundInRaid:k === 'FindItem'});
  qsetLocSync(c.id, itemLine(k, nm)); touch();
}
export function addGate(k, q){
  const L = ((q.conditions ??= {}).AvailableForStart ??= []), c = condBase();
  if (k === 'Quest') L.push({conditionType:'Quest', ...c, target:otherQuest(q._id), status:[4], availableAfter:0});
  else if (k === 'Level') L.push({conditionType:'Level', ...c, compareMethod:'>=', value:5});
  else if (k === 'Skill') L.push({conditionType:'Skill', ...c, compareMethod:'>=', target:'Endurance', value:3});
  else if (k === 'TraderStanding') L.push({conditionType:'TraderStanding', ...c, compareMethod:'>=', target:q.traderId, value:0.2});
  else if (k === 'HideoutArea') L.push({conditionType:'HideoutArea', ...c, areaType:11, compareMethod:'>=', value:1});
  touch();
}
export function addFailCond(k, q){
  const L = ((q.conditions ??= {}).Fail ??= []);
  L.push(k === 'Quest' ? {conditionType:'Quest', ...condBase(), target:otherQuest(q._id), status:[4]}
    : counter({conditionType:'VisitPlace', id:NEWID(), target:newZone(), value:1}));
  touch();
}
export function addReward(k, grp, q, tpl){
  const L = ((q.rewards ??= {})[grp] ??= []), id = NEWID(), index = L.length, iid = NEWID();
  if (k === 'Experience') L.push({id, index, type:'Experience', value:'1000'});
  else if (k === 'TraderStanding') L.push({id, index, type:'TraderStanding', target:q.traderId, value:'0.05'});
  else if (k === 'Money') L.push({id, index, type:'Item', target:iid, value:'50000', items:[{_id:iid, _tpl:'5449016a4bdc2d6f028b456f', upd:{StackObjectsCount:50000}}]});
  else if (k === 'Item') L.push({id, index, type:'Item', target:iid, value:'1', items:[{_id:iid, _tpl:tpl, upd:{StackObjectsCount:1}}]});
  else L.push({id, index, type:k, value:'1'});
  touch();
}
export function addFailRew(k, q){
  const L = ((q.rewards ??= {}).Fail ??= []), r = {id:NEWID(), index:L.length, type:k, value:k === 'TraderStanding' ? '-0.05' : '-500'};
  if (k === 'TraderStanding') r.target = q.traderId;
  L.push(r); touch();
}

export function createQuest(file, traderId, stay = false){
  const id = NEWID();
  Q.db.quests[id] = {_id:id, QuestName:qt('q_new_name'), traderId, location:'any', type:'Completion', side:'Pmc', image:'', restartable:false,
    instantComplete:false, secretQuest:false, isKey:false, canShowNotificationsInGame:true, status:0, name:`${id} name`, description:`${id} description`,
    note:'', startedMessageText:'', successMessageText:`${id} successMessageText`, failMessageText:'', changeQuestMessageText:'',
    acceptPlayerMessage:'', declinePlayerMessage:'', completePlayerMessage:'',
    conditions:{AvailableForStart:[], AvailableForFinish:[], Fail:[]}, rewards:{Started:[], Success:[], Fail:[]}};
  Q.db.owner[id] = file;
  for (const L of ['ch', 'en']){
    const T = (Q.db.locales[L] ??= {});
    T[`${id} name`] = qt('q_new_name'); T[`${id} description`] = qt('q_new_desc'); T[`${id} successMessageText`] = qt('q_new_mail');
  }
  if (!stay) Q.cur = id;
  touch();
  return id;
}
export function newSub(ch){
  const id = createQuest(Q.db.owner[ch._id], ch.traderId, true);
  keepEnd(ch, () => addSub(id, ch));
  return id;
}
export function newFileName(v){
  v = String(v ?? '').trim();
  if (!v) return null;
  if (!v.endsWith('.json')) v += '.json';
  const taken = [...(Q.db.files || []), ...(Q.db.brokenFiles || []), ...Object.values(Q.db.owner)];
  return !/^[^\\/:*?"<>|]+\.json$/i.test(v) || v.includes('..') || /[. ]$/.test(v) || taken.some(f => f.toLowerCase() === v.toLowerCase()) ? {bad:v} : {ok:v};
}
export function deleteQuest(id){
  const q = Q.db.quests[id], nm = qname(q);
  let cleaned = 0;
  for (const [oid, other] of Object.entries(Q.db.quests)){
    if (oid === id) continue;
    if (qafterL(other).includes(id)){ const rest = qafterL(other).filter(t => t !== id);
      if (Array.isArray(dig(other, 'visitapi.startAfter')) && rest.length) put(other, 'visitapi.startAfter', rest); else del(other, 'visitapi.startAfter'); cleaned++; }
    let hit = false;
    keepEnd(other, () => { for (const g of ['AvailableForStart', 'AvailableForFinish', 'Fail']){
      const L = other.conditions?.[g]; if (!L) continue;
      for (let i = L.length - 1; i >= 0; i--){
        if (L[i].conditionType !== 'Quest' || L[i].target !== id) continue;
        const gone = L[i]; L.splice(i, 1);
        if (gone.id) unlinkCondition(other, gone.id);
        dropLoc(condKeys([gone])); cleaned++; hit = true;
      }
    } });
    if (hit && isChap(other)) normFin(other);
  }
  for (const L of Object.values(Q.db.locales)) for (const k of Object.keys(L)) if (k.startsWith(id + ' ') || k === id) delete L[k];
  const orphans = [...condKeys(allConds(q)), ...Object.values(q.notes || {})];
  delete Q.db.quests[id]; delete Q.db.owner[id];
  dropLoc(orphans);
  if (Q.cur === id) Q.cur = Object.keys(Q.db.quests)[0] || null;
  touch();
  return [nm, cleaned];
}
export function setTrader(q, v){
  q.traderId = v;
  (q.conditions?.AvailableForStart || []).forEach(c => { if (c.conditionType === 'TraderLoyalty' || c.conditionType === 'TraderStanding') c.target = v; });
  touch();
}
