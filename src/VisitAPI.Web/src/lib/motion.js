export const moHas = mo => !!mo && mo.anims.length + mo.voices.length > 0;
export const moFind = (mo, k, id) => mo?.[k === 'anim' ? 'anims' : 'voices'].find(r => r.id === id) || null;
export const moFmt = s => (Math.round(s * 10) / 10).toFixed(s >= 10 ? 0 : 1).replace(/\.0$/, '');
export const secOk = s => /^[0-9]+(\.[0-9]+)?$/.test(String(s)) && +s > 0 && +s <= 600;
export function moBad(mo, n, k, T){
  const id = k === 'anim' ? n.anim : n.voice;
  if (!mo || !id) return null;
  if (!mo.stock) return k === 'anim' ? ['mo_bad_custom', mo.nick, id] : null;
  if ((k === 'voice' && n.voiceSec) || moFind(mo, k, id)) return null;
  const who = Object.hasOwn(mo.who[k], id) ? mo.who[k][id] : null;
  return ['mo_bad_' + k, mo.nick, id, who ? T('mo_who', who.join(T('list_sep'))) : T('mo_who0')];
}
export function moHold(mo, n){
  const v = !n.voice ? 0 : n.voiceSec ? +n.voiceSec || 0 : moFind(mo, 'voice', n.voice)?.sec || 0;
  const a = moFind(mo, 'anim', n.anim)?.sec || 0;
  return [Math.max(n.voiceSec ? v : Math.max(v, 1), a), a > v];
}
