<script>
  import { untrack } from 'svelte';
  import { Q, subConds, qname, qedgesUp, depths, dig, qafter, qafterName } from '../../shared/quest/index.js';
  import { panzoom } from './pan.svelte.js';
  import { goQuest } from './chap.svelte.js';
  import { pad2 } from '../../lib/pages.js';
  import { t } from './copy.js';

  let { ch } = $props();
  let box = $state();
  const pz = panzoom({min:.25, max:1.6});
  const W = 210, DX = 250, DY = 118;
  const V = $derived.by(() => {
    Q.rev; Q.lang;
    if (!ch) return {nodes:[], edges:[], ext:null};
    const conds = subConds(ch), subs = [...new Set(conds.map(c => c.target))].filter(x => Q.db.quests[x]), inside = new Set(subs);   /* 一条任务一张卡 */
    const pre = id => qedgesUp(id).filter(p => inside.has(p));
    const depth = depths(subs, pre);
    const cols = {}; subs.forEach(id => (cols[depth[id]] ??= []).push(id));
    const pos = {}; Object.keys(cols).forEach(c => cols[c].forEach((id, i) => { pos[id] = {x:+c * DX, y:i * DY}; }));
    const bad = new Set((Q.db.issues || []).filter(e => e.level === 'err').map(e => e.questId));
    const nodes = subs.map((id, n) => { const q = Q.db.quests[id];
      const chips = [['visitapi.autoStart', 'q_ch_auto'], ['visitapi.autoFinish', 'q_ch_autoFinish'], ['visitapi.dialogOnly', 'q_ch_dlg']].filter(([k]) => dig(q, k) === true).map(([, k]) => t(k));
      if (qafter(q)) chips.push(t('q_ch_after', qafterName(q)));
      if (qafter(q) || dig(q, 'visitapi.autoFinish') === true) chips.push(t('q_no50s'));
      return {id, n:pad2(n + 1), p:pos[id], name:qname(q), obj:(q.conditions?.AvailableForFinish || []).length, chips,
        fin:conds.find(c => c.target === id)?.isFinisher === true, bad:bad.has(id)}; });
    const edges = [];
    subs.forEach(id => pre(id).forEach(p => { const a = pos[p], b = pos[id], sx = a.x + W, sy = a.y + 18, tx = b.x, ty = b.y + 18, mx = (sx + tx) / 2;
      edges.push({k:p + '>' + id, d:`M${sx},${sy} H${mx} V${ty} H${tx}`, mx, tx, ty}); }));
    const ext = subs.length ? {x0:-10, y0:-10, x1:Math.max(...subs.map(i => pos[i].x + W)) + 10, y1:Math.max(...subs.map(i => pos[i].y + 104)) + 10} : null;
    return {nodes, edges, ext};
  });
  export function fit(){ pz.fit(box, V.ext, 24, .3); }
  const nCards = $derived(V.nodes.length), nLinks = $derived(V.edges.length);
  $effect(() => { nCards; nLinks; ch; untrack(fit); });
  $effect(() => { if (!box) return; const ro = new ResizeObserver(() => fit()); ro.observe(box); return () => ro.disconnect(); });
  const down = e => { if (!e.target.closest('.cz-qn')) pz.down(e); };
</script>

<!-- svelte-ignore a11y_no_static_element_interactions -->
<div class="cz-mat" class:panning={pz.V.panning} bind:this={box} onpointerdown={down} onwheel={e => pz.wheel(e, box)}>
  <div class="gframe" aria-hidden="true"><i></i><i></i><i></i><i></i></div>
  {#if !ch}<p class="cz-note">{t('czNoChap')}</p>
  {:else if !V.nodes.length}<p class="cz-note">{t('czNoSub')}</p>
  {:else}
    <div class="gvp" style:transform="translate({pz.V.x}px,{pz.V.y}px) scale({pz.V.s})">
      <svg class="gedge" aria-hidden="true">
        {#each V.edges as e (e.k)}<g><path d={e.d} /><path d="M{e.mx - 3.5},{e.ty - 3.5} l7,7 M{e.mx + 3.5},{e.ty - 3.5} l-7,7" /><path d="M{e.tx - 11},{e.ty - 4} l6,4 -6,4" /></g>{/each}
      </svg>
      {#each V.nodes as n (n.id)}
        <button class="cz-qn" class:fin={n.fin} class:bad={n.bad} type="button" data-cq={n.id} title={t('q_a_goto')} style:left="{n.p.x}px" style:top="{n.p.y}px" onclick={() => goQuest(n.id)}>
          <span class="qh"><em>{n.n}</em><i>{n.id.slice(0, 8)}</i></span>
          <span class="qb">{n.name}</span>
          <span class="qs"><span>{t('q_g_obj')} <b>{n.obj}</b></span>{#each n.chips as c}<i>{c}</i>{/each}{#if n.fin}<i class="end">{t('q_ch_fin')}</i>{/if}</span>
          <i class="in"></i><i class="out"></i>
        </button>
      {/each}
    </div>
  {/if}
</div>

<style>
  .cz-mat{position:absolute;inset:0;overflow:hidden;cursor:grab;user-select:none;touch-action:none;
    background:linear-gradient(rgba(48,63,104,.05) 1px,transparent 1px) 0 0/26px 26px,linear-gradient(90deg,rgba(48,63,104,.05) 1px,transparent 1px) 0 0/26px 26px,
      linear-gradient(rgba(48,63,104,.11) 1px,transparent 1px) 0 0/130px 130px,linear-gradient(90deg,rgba(48,63,104,.11) 1px,transparent 1px) 0 0/130px 130px,
      color-mix(in srgb,var(--nametag) 22%,var(--paper))}
  .cz-mat.panning{cursor:grabbing}
  .gframe{position:absolute;inset:10px;z-index:1;pointer-events:none}
  .gframe i{position:absolute;width:18px;height:18px;border:2px solid var(--line3)}
  .gframe i:nth-child(1){left:0;top:0;border-right:0;border-bottom:0}
  .gframe i:nth-child(2){right:0;top:0;border-left:0;border-bottom:0}
  .gframe i:nth-child(3){left:0;bottom:0;border-right:0;border-top:0}
  .gframe i:nth-child(4){right:0;bottom:0;border-left:0;border-top:0}
  .cz-note{position:absolute;left:50%;top:50%;width:min(420px,80%);margin:0;transform:translate(-50%,-50%);text-align:center;font:12.5px/1.7 var(--f-zh);color:var(--fg3);cursor:default}
  .gvp{position:absolute;left:0;top:0;transform-origin:0 0}
  .gedge{position:absolute;left:0;top:0;width:1px;height:1px;overflow:visible;pointer-events:none}
  .gedge path{fill:none;stroke:var(--fg3);stroke-opacity:.6;stroke-width:1.2;stroke-linejoin:miter;stroke-linecap:square}
  .cz-qn{position:absolute;width:210px;padding:0;text-align:left;background:var(--plate);box-shadow:0 0 0 1px var(--line2),0 4px 10px var(--sh);transition:box-shadow .15s}
  .cz-qn::before{content:"";position:absolute;left:0;top:0;bottom:0;width:3px;background:var(--peri)}
  .cz-qn::after{content:"";position:absolute;inset:4px 4px 4px 7px;outline:1px dashed var(--line2);pointer-events:none}
  .cz-qn.fin::before{background:var(--fg)}
  .cz-qn.bad::before{background:var(--bad)}
  .cz-qn:hover{box-shadow:0 0 0 1px var(--acc),0 8px 18px var(--sh)}
  .qh{display:flex;align-items:center;gap:6px;padding:7px 10px 6px 13px;border-bottom:1px solid var(--line)}
  .qh em{font:700 8px/1 var(--f-mono);font-style:normal;letter-spacing:.18em;padding:3px 6px;background:var(--ink2);color:var(--fg2)}
  .qh i{margin-left:auto;font:500 8.5px/1 var(--f-mono);font-style:normal;color:var(--fg3)}
  .qb{display:block;padding:7px 10px 2px 13px;font:600 13px/1.3 var(--f-zh);color:var(--fg);white-space:nowrap;overflow:hidden;text-overflow:ellipsis}
  .qs{display:flex;align-items:center;flex-wrap:wrap;gap:4px 8px;padding:3px 10px 8px 13px;font:600 9px/1.5 var(--f-mono);letter-spacing:.06em;color:var(--fg3)}
  .qs b{color:var(--fg2)}
  .qs i{max-width:100%;padding:1px 5px;background:var(--ink2);font:600 9px/1.4 var(--f-zh);font-style:normal;color:var(--fg2);overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
  .qs .end{background:var(--tag);color:var(--tag-ink)}
  .in{position:absolute;left:-5px;top:13px;width:9px;height:9px;color:var(--peri);
    background:linear-gradient(45deg,transparent calc(50% - 1px),currentColor calc(50% - 1px) calc(50% + 1px),transparent calc(50% + 1px)),linear-gradient(-45deg,transparent calc(50% - 1px),currentColor calc(50% - 1px) calc(50% + 1px),transparent calc(50% + 1px))}
  .out{position:absolute;right:-7px;top:12px;width:14px;height:14px;border-radius:50%;background:radial-gradient(circle,var(--paper) 0 2.6px,#b9c0cf 3px 4.4px,#7d8496 4.8px 5.6px,transparent 6px)}
</style>
