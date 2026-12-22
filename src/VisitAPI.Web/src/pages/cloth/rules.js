export const BPARTS = ['head', 'body', 'hands', 'feet', 'voice'];
export const BDEPS = [['body', 'hands']];
export const BW = 1000000;
export const BDIR = {head:'CustomHeads', voice:'CustomVoices', body:'CustomClothing', hands:'CustomClothing', feet:'CustomClothing'};
export const NICK = {assault:'Scav', marksman:'Scav sniper', pmcbot:'Raider', exusec:'Rogue', bossknight:'Knight', followerbigpipe:'Big Pipe',
  followerbirdeye:'Birdeye', bosskilla:'Killa', bossbully:'Reshala', bosstagilla:'Tagilla', bossgluhar:'Glukhar', bosssanitar:'Sanitar',
  bosskojaniy:'Shturman', bosszryachiy:'Zryachiy', sectantpriest:'Cultist priest', sectantwarrior:'Cultist', cursedassault:'Cursed Scav',
  crazyassaultevent:'Crazy Scav', arenafighterevent:'Arena fighter', gifter:'Santa'};

export const btype = f => (f || '').replace(/\.json$/i, '');
export const slotOf = (f, k) => f?.appearance?.[k] || {};
export function cus(f, wear, k){
  for (const id of Object.keys(slotOf(f, k))){
    const w = wear.find(x => x.parts[k] === id);
    if (w) return {id, w};
  }
  return null;
}
export const ref = (f, wear, k) => cus(f, wear, k)?.w.key || '';
export const mix = (f, wear) => BDEPS.filter(([a, b]) => ref(f, wear, a) !== ref(f, wear, b));
export const bad = (f, wear, k) => mix(f, wear).some(p => p.includes(k));
export const cusN = (f, wear) => BPARTS.filter(k => cus(f, wear, k)).length;
export const stateOf = (f, wear, k) => bad(f, wear, k) ? 'bad' : cus(f, wear, k) ? 'own' : 'def';
export const wname = (w, lang) => (lang === 'zh' ? w.zh : w.en) || w.en || w.key;
export const modName = dir => (dir || '').split(/[\\/]/).filter(Boolean).slice(-3, -2)[0] || '—';
export const issueText = (t, e) => t('qe_' + e.code, ...(e.args || []));

const has = (previews, id) => !!id && (previews || []).some(p => p.toLowerCase() === String(id).toLowerCase());
export function pic(previews, id, w){
  if (has(previews, id)) return id;
  if (w && has(previews, w.key)) return w.key;
  if (!w) return '';
  const flat = s => String(s).toLowerCase().replace(/\s+/g, '');
  const names = [w.zh, w.en].filter(Boolean).map(flat);
  let best = '';
  for (const p of previews || []){
    const n = flat(p);
    if (n && n.length > flat(best).length && names.some(x => x.startsWith(n))) best = p;
  }
  return best;
}
export function rows(wear, slot, q){
  const s = (q || '').trim().toLowerCase();
  return wear.filter(w => w.parts[slot]).filter(w => !s || (w.zh + w.en + w.parts[slot]).toLowerCase().includes(s));
}
const lower = n => btype(n).toLowerCase();
export const typesLeft = bd => { const have = new Set([...Object.keys(bd.files || {}), ...(bd.brokenFiles || [])].map(lower)); return (bd.botTypes || []).filter(t => !have.has(t)); };
export function newBotCheck(bd, typed){
  const name = String(typed || '').trim().toLowerCase();
  const err = Object.keys(bd.files || {}).some(n => lower(n) === name) ? 'frNewHas'
    : (bd.brokenFiles || []).some(n => lower(n) === name) ? 'frNewBroken'
    : !(bd.botTypes || []).includes(name) ? 'frNewBad' : '';
  return {name, err};
}
