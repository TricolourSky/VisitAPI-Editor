<script>
  import Tile from './Tile.svelte';
  import { as, sizeOf } from './assort.svelte.js';
  import { addPick } from './edit.js';
  import { COLS, ROWS, llOf, pack, roots } from './rules.js';
  import { pad2 } from '../../lib/pages.js';
  import { t } from './copy.js';

  let wall = $state(), c = $state(60);
  const placed = $derived(pack(roots(as.sc).map(i => { const [w, h] = sizeOf(i._tpl); return {id:i._id, w, h, ll:llOf(as.sc, i._id)}; })));
  const rows = $derived(Math.max(ROWS, ...placed.map(p => p.y + p.h)));
  const free = $derived.by(() => {
    const cellsOf = p => Array.from({length:p.w * p.h}, (_, k) => (p.x + k % p.w) + ',' + (p.y + Math.floor(k / p.w)));
    const taken = new Set(placed.flatMap(cellsOf));
    const all = Array.from({length:rows * COLS}, (_, k) => [k % COLS, Math.floor(k / COLS)]);
    return all.filter(([x, y]) => !taken.has(x + ',' + y));
  });
  function measure(){
    const m = wall?.closest('.as-main'); if (!m || !m.clientWidth) return;
    const cs = getComputedStyle(m), W = m.clientWidth - parseFloat(cs.paddingLeft) - parseFloat(cs.paddingRight) - 34;
    const H = m.clientHeight - wall.offsetTop - parseFloat(cs.paddingBottom) - 4;
    c = Math.round(Math.max(46, Math.min(88, W / COLS, H / ROWS)));
  }
  $effect(() => {
    let f = 0;
    const m = wall.closest('.as-main'), ro = new ResizeObserver(() => { cancelAnimationFrame(f); f = requestAnimationFrame(measure); });
    [m, ...m.children].forEach(e => { if (!e.contains(wall)) ro.observe(e); });
    ro.observe(m);
    return () => { ro.disconnect(); cancelAnimationFrame(f); };
  });
</script>

<div class="as-wb" style:--c="{c}px" class:small={c < 60}>
  <div class="as-rx" aria-hidden="true">{#each Array.from({length:COLS}, (_, i) => i + 1) as n (n)}<i>{n}</i>{/each}</div>
  <div class="as-wall" bind:this={wall} data-tour="a_wall" style:height="calc(var(--c) * {rows} + 2px)">
    {#each Array.from({length:rows}, (_, y) => y) as y (y)}<span class="as-rule" class:over={y >= ROWS} style:top="calc(var(--c) * {y} + var(--c) / 2 - 4px)">{pad2(y + 1)}</span>{/each}
    {#each free as [x, y] (x + ',' + y)}
      <button class="as-cell" type="button" title={t('asWallTip')} aria-label={t('asWallTip')} style:left="calc(var(--c) * {x} + 1px)" style:top="calc(var(--c) * {y} + 1px)" onclick={addPick}></button>
    {/each}
    {#each placed as p (p.id)}<Tile {p} />{/each}
  </div>
</div>

<style>
  .as-wb{flex:none;padding-left:34px}
  .as-rx{display:flex;width:calc(var(--c) * 10 + 2px);margin-bottom:5px;padding-left:1px}
  .as-rx i{width:var(--c);text-align:center;font:600 9px/1 var(--f-mono);font-style:normal;color:var(--fg3)}
  .as-wall{position:relative;width:calc(var(--c) * 10 + 2px);background:
    radial-gradient(circle,rgba(var(--acc-rgb),.2) 1.6px,transparent 2.2px) 0 0/calc(var(--c) / 2) calc(var(--c) / 2),
    linear-gradient(180deg,color-mix(in srgb,var(--ink2) 70%,var(--plate)),color-mix(in srgb,var(--ink3) 55%,var(--plate)));
    box-shadow:inset 0 0 0 1px var(--line3),0 18px 40px var(--sh)}
  .as-rule{position:absolute;left:-32px;width:24px;text-align:right;font:600 9px/1 var(--f-mono);color:var(--fg3)}
  .as-rule.over{color:var(--warn)}
  .as-cell{position:absolute;width:var(--c);height:var(--c)}
  .as-cell:hover,.as-cell:focus-visible{background:color-mix(in srgb,var(--acc) 8%,transparent);outline:1px dashed var(--acc);outline-offset:-3px}
  .as-cell:hover::after,.as-cell:focus-visible::after{content:"＋";position:absolute;inset:0;display:grid;place-items:center;font:300 22px/1 var(--f-ui);color:var(--acc)}
</style>
