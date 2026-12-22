import { TOK, tokUrl } from './api.js';

export const conn = $state({dead:false});
const alive = () => { conn.dead = false; };
const gone = () => { conn.dead = true; };
const ping = () => fetch('/api/ping').then(r => { if (r.ok) alive(); }, gone);

export function connect(){
  ping(); setInterval(ping, 10000);
  try {
    const live = new EventSource(tokUrl('/live'));
    live.onopen = alive;
    live.onerror = () => {
      if (live.readyState === EventSource.CLOSED) gone();
      else setTimeout(() => { if (live.readyState !== EventSource.OPEN) gone(); }, 2500);
    };
  } catch (e) { }
  addEventListener('visibilitychange', () => { if (!document.hidden) ping(); });
  addEventListener('focus', ping);
  addEventListener('pagehide', () => { try { fetch('/api/bye', {method:'POST', keepalive:true, headers:{'X-Token':TOK}}); } catch (e) {} });
}
