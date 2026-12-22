<script>
  import { dlg } from '../../lib/dialogue.svelte.js';
  import { TW } from '../../lib/route.js';
  import { t } from '../copy.js';

  const doc = $derived(dlg.doc), R = $derived(dlg.R);
  const g = $derived.by(() => {
    const last = R.bands[R.bands.length - 1], W = Math.max(TW, ...doc.order.map(id => R.P[id].x + TW)), y = (last ? last.y + last.h : 0) + 110;
    const w = 470, h = 172, x0 = Math.round(W / 2 - w / 2);
    return {y, w, h, x0, sx:x0 + w - 70, gap:Math.min(22, (h + 4) / Math.max(1, R.bands.length))};
  });
  const chars = $derived([...doc.order.map(id => { const n = doc.nodes[id]; return [n.npc, ...n.narr.map(x => x.text), ...n.opts.map(o => o.t)].join(''); }).join('').replace(/\s|\{[^}]*\}/g, '')].length);
  const bad = $derived(dlg.iss.length);
  const today = new Date().toISOString().slice(0, 10).replace(/-/g, '.');
</script>

<svg class="pocket" width="1" height="1" aria-hidden="true">
  <rect class="pk-sh" x={g.x0 + 10} y={g.y + 16} width={g.w} height={g.h} /><rect class="pk" x={g.x0} y={g.y} width={g.w} height={g.h} />
  <path d="M{g.x0} {g.y + 40}H{g.x0 + g.w}" stroke="#d6ddeb" /><path class="st" d="M{g.sx} {g.y - 18}h22V{g.y + g.h + 30}l-11 15l-11-15z" />
  {#each R.bands as _, i}<circle class="ey" cx={g.sx + 11} cy={(g.y + 16 + i * g.gap).toFixed(1)} r="4.2" />{/each}
  <text class="tk" x={g.x0 + 26} y={g.y + 26}>{t('cpTag')}</text>
  <text class="t1" x={g.x0 + 26} y={g.y + 86}>{t('cpEnd')}</text>
  <text class="t2" x={g.x0 + 26} y={g.y + 116}>{String(doc.name || '').toUpperCase()} · {doc.order.length} NODES · {R.bands.length} LINES · {chars} CHARS</text>
  <rect x={g.x0 + 26} y={g.y + 138} width="8" height="8" style:fill="var({bad ? '--warn' : '--ok'})" />
  <text class="sg" x={g.x0 + 42} y={g.y + 146} style:fill="var({bad ? '--warn' : '--ok'})">{t(bad ? 'cpTodo' : 'cpOk')} · {bad ? bad + ' ISSUES' : today}</text>
</svg>

<style>
  .pocket{position:absolute;left:0;top:0;overflow:visible;pointer-events:none}
  .pk{fill:#fbfcff}
  .pk-sh{fill:rgba(0,0,0,.28)}
  .st{fill:var(--strap)}
  .ey{fill:none;stroke:#cfd5e2;stroke-width:2}
  .tk{font:700 10px var(--f-mono);letter-spacing:.24em;fill:var(--ink-fg3)}
  .t1{font:500 26px var(--f-zhs);letter-spacing:.26em;fill:var(--ink-fg)}
  :global(:root:lang(en)) .t1{font:italic 400 31px var(--f-serif);letter-spacing:.02em}
  .t2{font:600 10.5px var(--f-mono);letter-spacing:.18em;fill:var(--ink-fg3)}
  .sg{font:700 11px var(--f-mono);letter-spacing:.2em}
</style>
