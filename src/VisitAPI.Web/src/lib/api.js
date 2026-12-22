export const TOK = document.querySelector('meta[name=tok]')?.content || '';
export const api = (u, o = {}) => fetch(u, {...o, headers:{...(o.headers || {}), 'X-Token':TOK, 'X-Lang':document.documentElement.lang === 'en' ? 'en' : 'zh'}})
  .then(async r => {
    if (!r.ok) throw Object.assign(new Error((await r.text()) || String(r.status)), {status:r.status});
    return r.headers.get('content-type')?.includes('json') ? r.json() : r.text();
  });
export const post = (u, body) => api(u, {method:'POST', headers:{'Content-Type':'application/json'}, body:JSON.stringify(body)});
export const errText = e => { const m = String(e?.message || e || ''); let j = null; try { j = JSON.parse(m); } catch (x) {} return String(j?.why || j?.error || m).slice(0, 160); };
export function tokUrl(path, params = {}){
  const q = Object.entries(params).map(([k, v]) => k + '=' + encodeURIComponent(v));
  return path + '?' + [...q, 't=' + encodeURIComponent(TOK)].join('&');
}
export const mediaUrl = (name, sub = 'images/dialogue') => tokUrl('/media', {path:sub + '/' + name});
