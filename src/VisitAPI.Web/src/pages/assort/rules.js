export const RUB = '5449016a4bdc2d6f028b456f';
const USD = '5696686a4bdc2da3298b456a', EUR = '569668774bdc2da2298b4568';
export const CURS = [[RUB, '₽', 'asCurRUB'], [USD, '$', 'asCurUSD'], [EUR, '€', 'asCurEUR']];
export const COLS = 10, ROWS = 12;

export const keyOf = s => s.file + (s.kind === 'wtt' ? '#' + s.trader : '');
export const refOf = (bd, key) => bd?.schemes?.find(s => keyOf(s) === key) || null;
export function schemeOf(bd, key){
  const s = refOf(bd, key), root = s && bd.files?.[s.file];
  return !root ? null : s.kind === 'wtt' ? root[s.trader] || null : root;
}
export const roots = sc => (sc?.items || []).filter(i => i.slotId === 'hideout');
export const kids = (sc, id) => (sc?.items || []).filter(i => i.parentId === id);
export function chain(sc, id){
  const dead = new Set([id]);
  for (let n = -1; n !== dead.size;){ n = dead.size; for (const it of sc.items || []) if (dead.has(it.parentId)) dead.add(it._id); }
  return dead;
}
export const priceOf = (sc, id) => sc.barter_scheme?.[id]?.[0]?.[0] || {};
export const llOf = (sc, id) => sc.loyal_level_items?.[id] || 1;
export const isCur = tpl => CURS.some(([c]) => c === tpl);
export const symOf = tpl => (CURS.find(c => c[0] === tpl) || CURS[0])[1];
export function flat(sc, id){
  const b = sc.barter_scheme?.[id];
  if (!b || !b.length) return true;
  if (b.length !== 1 || (b[0]?.length ?? 0) > 1) return false;
  const t = b[0]?.[0]?._tpl;
  return !t || isCur(t);
}
export const barterLines = (sc, id) => (Array.isArray(sc.barter_scheme?.[id]) ? sc.barter_scheme[id] : [])
  .map(or => (Array.isArray(or) ? or : []).filter(Boolean)).filter(or => or.length);
export function totals(sc){
  const sum = {}; let barter = 0;
  for (const i of roots(sc)){
    const p = priceOf(sc, i._id), t = p._tpl || RUB;
    if (isCur(t)) sum[t] = (sum[t] || 0) + Number(p.count || 0); else barter++;
  }
  return {sum, barter};
}
export const toInt = (n, lo) => Number.isFinite(n) ? Math.max(lo, Math.trunc(n)) : lo;
export const newId = () => Array.from({length:24}, () => '0123456789abcdef'[Math.floor(Math.random() * 16)]).join('');
export const modName = dir => (dir || '').split(/[\\/]/).filter(Boolean).slice(-2, -1)[0] || '—';
export const issueText = (t, e) => t('qe_' + e.code, ...(e.args || []));
export const changedFiles = (files, was) => Object.fromEntries(Object.entries(files || {}).filter(([k, v]) => JSON.stringify(v) !== was[k]));

export function money(n){
  const v = Number(n || 0), [i, d] = String(Math.abs(v)).split('.');
  return (v < 0 ? '-' : '') + i.replace(/\B(?=(\d{3})+(?!\d))/g, ' ') + (d ? '.' + d : '');
}
export function short(n){
  const v = Number(n || 0);
  if (v >= 1e6 && Number.isInteger(v / 1e4)) return v / 1e6 + 'M';
  if (v >= 1e4 && Number.isInteger(v / 10)) return v / 1e3 + 'K';
  return money(v);
}
export const ROMAN = ['—', 'I', 'II', 'III', 'IV'];

export function pack(ps){
  const used = [];
  const free = (x, y, w, h) => {
    if (x + w > COLS) return false;
    for (let j = y; j < y + h; j++)
      for (let i = x; i < x + w; i++) if (used[j]?.[i]) return false;
    return true;
  };
  return ps.slice().sort((a, b) => a.ll - b.ll).map(p => {
    const w = Math.min(COLS, Math.max(1, p.w)), h = Math.max(1, p.h);
    for (let y = 0; ; y++)
      for (let x = 0; x + w <= COLS; x++) if (free(x, y, w, h)){
        for (let j = y; j < y + h; j++){ used[j] ??= []; for (let i = x; i < x + w; i++) used[j][i] = 1; }
        return {...p, w, h, x, y};
      }
  });
}
export function bars(id){
  const bs = [...String(id)].map((c, i) => [i % 2 ? 'transparent' : 'var(--fg)', 2 + parseInt(c, 16) % 3 * 2 || 2]);
  const tot = bs.reduce((s, b) => s + b[1] + 1, 0);
  let x = 0;
  const stops = bs.map(([c, w]) => {
    const a = x / tot * 100, b = (x + w) / tot * 100;
    x += w + 1;
    return `${c} ${a.toFixed(2)}% ${b.toFixed(2)}%,transparent ${b.toFixed(2)}% ${(x / tot * 100).toFixed(2)}%`;
  });
  return 'linear-gradient(90deg,' + stops.join(',') + ')';
}
