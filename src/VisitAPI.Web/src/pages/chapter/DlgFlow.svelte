<script>
  import { untrack } from 'svelte';
  import { Q, subConds } from '../../shared/quest/index.js';
  import { dlg, openFile, select } from '../../lib/dialogue.svelte.js';
  import { qids } from '../../lib/dlg.js';
  import { nodeOrder } from '../../lib/dlgedit.js';
  import { optActs } from '../../lib/optrules.js';
  import { doneOwner } from '../../lib/questref.svelte.js';
  import { hasNode } from '../../lib/trig.js';
  import { TW, TH, linkD, bounds, laneName } from '../../lib/route.js';
  import { go, toast } from '../../lib/shell.svelte.js';
  import { panzoom } from './pan.svelte.js';
  import { chDlgFile, chDlgOpen } from './chap.svelte.js';
  import { t } from './copy.js';

  let { ch } = $props();
  let box = $state();
  const pz = panzoom({min:.2, max:2});
  const open = $derived(!!ch && chDlgOpen(ch));
  const doc = $derived(open ? dlg.doc : null), R = $derived(open ? dlg.R : null);
  const lit = $derived.by(() => {
    if (!open) return new Map();
    Q.rev;
    const A = x => doc.alias?.[x] || x, ids = new Set([ch._id, ...subConds(ch).map(c => c.target)]), has = q => !!q && ids.has(A(q));
    const out = new Map(), tag = (n, k) => { if (!hasNode(doc, n)) return; if (!out.has(n)) out.set(n, new Set()); out.get(n).add(k); };
    for (const n of nodeOrder(doc)) for (const o of doc.nodes[n].opts){
      for (const a of optActs(o)) if (qids(a.q).some(has)) tag(n, a.kind === 'accept' ? 'ACCEPT' : 'HAND-IN');
      if ([o.gate, o.gate2].some(g => g && has(g.q)) || (o.done && has(doneOwner(o.done)))) tag(n, 'IF');
      if (o.setst && has(o.setst.q)) tag(n, 'STATUS');
    }
    for (const x of doc.triggers || [])
      if (x.node && [x.accept, x.finish, x.start, x.fail, x.gate.split('=')[0]].some(has)) tag(x.node === '@start' ? doc.start : x.node, 'TRIGGER');
    return out;
  });
  const tiles = $derived(doc ? doc.order.map(id => { const n = doc.nodes[id];
    return {id, p:R.P[id], txt:String(n.npc || (n.narr || []).map(x => x.text).join(' ') || ''), k:[...(lit.get(id) || [])]}; }) : []);
  export function fit(){ if (!doc || !box) return; const b = bounds(doc, R); pz.fit(box, {x0:b.x, y0:b.y, x1:b.x + b.w, y1:b.y + b.h}, 28, .25); }
  $effect(() => { doc; ch; untrack(fit); });
  $effect(() => { if (!box) return; const ro = new ResizeObserver(() => fit()); ro.observe(box); return () => ro.disconnect(); });
  const down = e => { if (!e.target.closest('.cz-tl, .pbtn')) pz.down(e); };
  const goNode = id => { select(id); go('dlg'); };
  async function openIt(){ try { await openFile(chDlgFile(ch)); } catch (e){ toast(t('ch_flow_open', chDlgFile(ch)) + ': ' + e.message, 'bad'); } }
</script>

<!-- svelte-ignore a11y_no_static_element_interactions -->
<div class="cz-mat" class:panning={pz.V.panning} bind:this={box} onpointerdown={down} onwheel={e => pz.wheel(e, box)}>
  <div class="gframe" aria-hidden="true"><i></i><i></i><i></i><i></i></div>
  {#if !ch}<p class="cz-note">{t('czNoChap')}</p>
  {:else if !open}
    <div class="cz-note"><p>{t(ch.traderId ? 'ch_flow_nodlg' : 'st_need_trader')}</p>{#if ch.traderId}<button class="pbtn" type="button" data-copen onclick={openIt}>{t('ch_flow_open', chDlgFile(ch))}</button>{/if}</div>
  {:else}
    <div class="gvp" style:transform="translate({pz.V.x}px,{pz.V.y}px) scale({pz.V.s})">
      {#each R.bands as b, i (i)}<span class="lane" style:top="{b.y + 14}px">{laneName(R, b)}</span>{/each}
      <svg class="gedge" aria-hidden="true">{#each R.edges as e (e.from + ':' + e.ri)}<path class:on={lit.has(e.from) && lit.has(e.to)} d={linkD(R, e)} />{/each}</svg>
      {#each tiles as n (n.id)}
        <button class="cz-tl" class:lit={n.k.length} class:dim={lit.size > 0 && !n.k.length} type="button" data-tl={n.id} data-cnode={n.k.length ? n.id : undefined}
          title={t('ch_flow_godlg')} style:left="{n.p.x}px" style:top="{n.p.y}px" style:width="{TW}px" style:height="{TH}px" onclick={() => goNode(n.id)}>
          <span class="id">{n.id}{#each n.k as k}<i>{k}</i>{/each}</span><span class="tx">{n.txt}</span></button>
      {/each}
    </div>
    <span class="cz-hint">{t('czDlgHint')}</span>
  {/if}
</div>

<style>
  .cz-mat{position:absolute;inset:0;overflow:hidden;cursor:grab;user-select:none;touch-action:none;
    background:linear-gradient(rgba(255,255,255,.04) 1px,transparent 1px) 0 0/26px 26px,linear-gradient(90deg,rgba(255,255,255,.04) 1px,transparent 1px) 0 0/26px 26px,
      linear-gradient(rgba(255,255,255,.08) 1px,transparent 1px) 0 0/130px 130px,linear-gradient(90deg,rgba(255,255,255,.08) 1px,transparent 1px) 0 0/130px 130px,var(--char)}
  .cz-mat.panning{cursor:grabbing}
  .gframe{position:absolute;inset:10px;z-index:1;pointer-events:none}
  .gframe i{position:absolute;width:18px;height:18px;border:2px solid rgba(255,255,255,.25)}
  .gframe i:nth-child(1){left:0;top:0;border-right:0;border-bottom:0}
  .gframe i:nth-child(2){right:0;top:0;border-left:0;border-bottom:0}
  .gframe i:nth-child(3){left:0;bottom:0;border-right:0;border-top:0}
  .gframe i:nth-child(4){right:0;bottom:0;border-left:0;border-top:0}
  .cz-note{position:absolute;left:50%;top:50%;width:min(420px,80%);margin:0;transform:translate(-50%,-50%);text-align:center;font:12.5px/1.7 var(--f-zh);color:rgba(255,255,255,.7);cursor:default}
  .cz-note p{margin:0 0 12px}
  .cz-note .pbtn{display:inline-flex;height:30px;padding:0 12px;box-shadow:inset 0 0 0 1px rgba(255,255,255,.5);color:#fff;font-size:12px}
  .cz-note .pbtn:hover{box-shadow:inset 0 0 0 1px #fff}
  .gvp{position:absolute;left:0;top:0;transform-origin:0 0}
  .lane{position:absolute;left:0;font:600 8px/1 var(--f-mono);letter-spacing:.22em;color:rgba(255,255,255,.45);white-space:nowrap;text-transform:uppercase}
  .gedge{position:absolute;left:0;top:0;width:1px;height:1px;overflow:visible;pointer-events:none}
  .gedge path{fill:none;stroke:#aab4cc;stroke-opacity:.5;stroke-width:1.2;stroke-linejoin:miter}
  .gedge path.on{stroke:#fff;stroke-opacity:.9;stroke-width:1.6}
  .cz-tl{position:absolute;display:grid;align-content:start;gap:4px;padding:7px 9px;text-align:left;background:var(--plate);color:var(--fg);box-shadow:0 0 0 1px rgba(255,255,255,.18),0 6px 14px rgba(0,0,0,.35);transition:opacity .2s,box-shadow .15s}
  .cz-tl.dim{opacity:.28}
  .cz-tl.dim:hover{opacity:.8}
  .cz-tl.lit{box-shadow:0 0 0 2px var(--acc),0 6px 14px rgba(0,0,0,.35)}
  .cz-tl:hover{box-shadow:0 0 0 2px var(--acc-hi),0 6px 14px rgba(0,0,0,.35)}
  .cz-tl .id{display:flex;align-items:center;gap:4px;font:700 10px/1 var(--f-mono);color:var(--fg);overflow:hidden;white-space:nowrap}
  .cz-tl .id i{font:600 7.5px/1 var(--f-mono);font-style:normal;letter-spacing:.14em;padding:2px 4px;background:var(--acc-fill);color:#fff}
  .cz-tl .id i:first-of-type{margin-left:auto}
  .cz-tl .tx{font:11px/1.45 var(--f-zh);color:var(--fg2);overflow:hidden;display:-webkit-box;-webkit-line-clamp:2;-webkit-box-orient:vertical}
  .cz-hint{position:absolute;z-index:3;right:20px;bottom:14px;max-width:70%;overflow:hidden;text-overflow:ellipsis;white-space:nowrap;font:500 9px/1 var(--f-mono);letter-spacing:.14em;color:rgba(255,255,255,.55);pointer-events:none}
</style>
