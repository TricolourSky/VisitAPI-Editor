import { CURRENCY } from '../../shared/quest/index.js';

const CODE = {Kills:'KILL', HandoverItem:'HAND', FindItem:'FIND', VisitPlace:'VISIT', Skill:'SKILL', ExitStatus:'EXIT', TransitionLocation:'TRANSIT',
  HideoutArea:'AREA', Quest:'QUEST', Level:'LEVEL', TraderStanding:'REP', TraderLoyalty:'LL', LeaveItemAtLocation:'PLACE', PlaceBeacon:'BEACON',
  CounterCreator:'COUNT', WeaponAssembly:'BUILD', SellItemToTrader:'SELL', Exploration:'VISIT'};
export const kindCode = k => CODE[k] || String(k || '?').toUpperCase().slice(0, 7);
export const rewCode = r => r.type === 'Experience' ? 'EXP' : r.type === 'Item' ? CURRENCY[r.items?.[0]?._tpl]?.code || 'ITEM' : r.type === 'TraderStanding' ? 'REP'
  : r.type === 'TraderUnlock' ? 'UNLOCK' : String(r.type || '?').toUpperCase().slice(0, 7);
