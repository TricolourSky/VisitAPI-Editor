<script>
  import { as, nameOf, sizeOf } from './assort.svelte.js';
  import { bars, barterLines, flat, llOf, money, priceOf, symOf } from './rules.js';
  import { itemsLoad } from '../../shared/items/items.svelte.js';
  import { ui } from '../../lib/prefs.svelte.js';
  import { t } from './copy.js';

  let { it } = $props();
  const sc = $derived(as.sc), id = $derived(it._id), wh = $derived(sizeOf(it._tpl));
  const lim = $derived(it.upd?.BuyRestrictionMax), pr = $derived(priceOf(sc, id)), fl = $derived(flat(sc, id));
  const name = $derived(nameOf(it._tpl)), other = $derived(nameOf(it._tpl, ui.lang !== 'zh'));
  $effect(() => { if (!fl) itemsLoad(); });
</script>

<div class="as-label" style:--bc={bars(id)}>
  <div class="row"><em>LL{llOf(sc, id)}</em><span>{wh[0]}×{wh[1]}</span><span>{lim > 0 ? t('asLimitN', lim) : t('asNoLimit')}</span>
    <span>{it.upd?.UnlimitedCount ? '∞' : it.upd?.StackObjectsCount ?? 0}</span></div>
  <p class="n1">{name}</p>{#if other !== name}<p class="n2">{other}</p>{/if}
  {#if fl}
    <div class="pr"><b>{money(pr.count)}</b><span>{symOf(pr._tpl)}</span></div>
  {:else}
    <ul class="as-bt">{#each barterLines(sc, id) as or, i (i)}<li>{or.map(x => (x.count ?? 1) + ' × ' + nameOf(x._tpl) + (x.onlyFunctional ? t('asOnlyFn') : '')).join(' ＋ ')}</li>{/each}</ul>
  {/if}
  <div class="bc"></div><code>{id}</code>
</div>

<style>
  .as-label{position:relative;margin:16px 20px 0;padding:14px 16px 12px;background:var(--plate);box-shadow:0 0 0 1px var(--line3),0 14px 30px var(--sh)}
  .as-label::before{content:"";position:absolute;left:0;right:0;top:0;height:5px;background:var(--acc)}
  .row{display:flex;align-items:center;gap:10px;font:600 9px/1 var(--f-mono);letter-spacing:.14em;color:var(--fg2)}
  .row em{font-style:normal;padding:3px 6px;background:var(--acc-fill);color:var(--acc-ink)}
  .n1{margin:10px 0 2px;font:600 14px/1.35 var(--f-zh);color:var(--fg)}
  .n2{margin:0;font:italic 400 12px/1.2 var(--f-serif);color:var(--fg3)}
  .pr{display:flex;align-items:baseline;gap:8px;margin:12px 0 8px;min-width:0}
  .pr b{min-width:0;font:400 46px/.9 var(--f-serif);letter-spacing:-.01em;color:var(--fg);overflow-wrap:anywhere}
  .pr span{font:400 24px/1 var(--f-serif);color:var(--fg2)}
  .as-bt{margin:10px 0 8px;padding:0;font:12.5px/1.6 var(--f-zh);color:var(--fg)}
  .as-bt li{list-style:none}
  .bc{height:30px;margin-top:10px;background:var(--bc);background-size:100% 100%}
  code{display:block;margin-top:4px;font:500 9.5px/1 var(--f-mono);letter-spacing:.3em;color:var(--fg3);overflow-wrap:anywhere}
</style>
