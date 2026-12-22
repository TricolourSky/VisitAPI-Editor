<script>
  import Swatch from './Swatch.svelte';
  import Figure from './Figure.svelte';
  import { cloth } from './cloth.svelte.js';
  import { stateOf } from './rules.js';

  const ANCH = {head:[83, 54], hands:[42, 252], feet:[80, 360], voice:[166, 54], body:[170, 150]};
  let board = $state(), lines = $state([]);
  function measure(){
    const fig = board?.querySelector('.fr-fig svg');
    if (!fig || !board.offsetWidth) return;
    const B = board.getBoundingClientRect(), F = fig.getBoundingClientRect(), k = F.width / 220;
    lines = [...board.querySelectorAll('.fr-sw')].map(el => {
      const p = el.dataset.part, r = el.getBoundingClientRect(), left = el.parentElement.classList.contains('l');
      const ax = F.left - B.left + ANCH[p][0] * k, ay = F.top - B.top + ANCH[p][1] * k;
      const ex = (left ? r.right : r.left) - B.left, ey = r.top - B.top + r.height / 2, kx = ex + (ax - ex) * .45;
      return {p, ax, ay, d:`M${ex.toFixed(1)} ${ey.toFixed(1)}H${kx.toFixed(1)}L${ax.toFixed(1)} ${ay.toFixed(1)}`};
    });
  }
  $effect(() => {
    const ro = new ResizeObserver(measure);
    [board, ...board.querySelectorAll('.fr-sw, .fr-fig')].forEach(e => ro.observe(e));
    return () => ro.disconnect();
  });
</script>

<div class="fr-board" bind:this={board} data-tour="b_grp">
  <svg class="fr-lines" aria-hidden="true">
    {#each lines as l (l.p)}
      {@const st = stateOf(cloth.file, cloth.wear, l.p)}
      <path class={st} d={l.d} data-part={l.p}/><circle class={st} cx={l.ax.toFixed(1)} cy={l.ay.toFixed(1)} r="3"/>
    {/each}
  </svg>
  <div class="fr-col l">{#each ['head', 'hands', 'feet'] as k (k)}<Swatch {k} />{/each}</div>
  <Figure />
  <div class="fr-col r">{#each ['voice', 'body'] as k (k)}<Swatch {k} />{/each}</div>
</div>

<style>
  .fr-board{position:relative;display:grid;grid-template-columns:minmax(0,1fr) 220px minmax(0,1fr);gap:30px;align-items:center;margin-top:16px;min-height:480px}
  .fr-col{position:relative;z-index:1;display:grid;gap:18px;align-content:center}
  .fr-col.l{justify-items:end}
  .fr-col.r{justify-items:start}
  .fr-lines{position:absolute;left:0;top:0;width:100%;height:100%;overflow:visible;pointer-events:none;z-index:0}
  .fr-lines path{fill:none;stroke:var(--fg3);stroke-width:1}
  .fr-lines circle{fill:var(--plate);stroke:var(--fg3);stroke-width:1.4}
  .fr-lines .own{stroke:var(--acc)}
  .fr-lines .bad{stroke:var(--bad)}
  @media (max-width:860px){
    .fr-board{grid-template-columns:minmax(0,1fr);min-height:0}
    .fr-col.l,.fr-col.r{justify-items:stretch}
    .fr-lines{display:none}
  }
</style>
