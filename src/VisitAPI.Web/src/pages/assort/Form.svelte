<script>
  import Num from './Num.svelte';
  import Box from './Box.svelte';
  import { as, isBox, sizeOf } from './assort.svelte.js';
  import { remove, setCur, setLL, setLimit, setPrice, setStock, setUnl, swap } from './edit.js';
  import { CURS, RUB, chain, flat, llOf, priceOf } from './rules.js';
  import { pickItem } from '../../shared/items/items.svelte.js';
  import { ui } from '../../lib/prefs.svelte.js';
  import { t } from './copy.js';

  let { it } = $props();
  const sc = $derived(as.sc), id = $derived(it._id), wh = $derived(sizeOf(it._tpl)), ll = $derived(llOf(sc, id));
  const fl = $derived(flat(sc, id)), cur = $derived(priceOf(sc, id)._tpl || RUB), inf = $derived(!!it.upd?.UnlimitedCount);
  const box = $derived(isBox(it._tpl)), parts = $derived(chain(sc, id).size - 1);
  const swapPick = () => pickItem({title:t('asPickSwap'), zh:ui.lang === 'zh', pick:x => swap(id, x.id)});
  function llKey(e){
    const to = {ArrowRight:ll + 1, ArrowUp:ll + 1, ArrowLeft:ll - 1, ArrowDown:ll - 1, Home:1, End:4}[e.key];
    if (to == null) return;
    const g = e.currentTarget;
    e.preventDefault(); setLL(id, to);
    queueMicrotask(() => g.querySelector('[aria-checked="true"]')?.focus());
  }
</script>

{#snippet seg(opts, on, pick, label)}
  <div class="as-fseg" role="group" aria-label={label}>{#each opts as [v, l] (v)}<button type="button" aria-pressed={on === v} onclick={() => pick(v)}>{l}</button>{/each}</div>
{/snippet}

<div class="as-form">
  <div class="as-f"><b>{t('asItem')}<small>ITEM</small></b>
    <div class="ln"><span class="as-dim">{t('asCells', wh[0], wh[1])}</span><button class="pbtn" type="button" data-act="swap" onclick={swapPick}>{t('asSwap')}</button></div></div>
  {#if fl}
    <div class="as-f"><b>{t('asPrice')}<small>PRICE</small></b>
      <div class="ln"><Num get={() => priceOf(sc, id).count ?? 0} set={v => setPrice(id, Number(v))} step="any" wide label={t('asPrice')} />
        {@render seg(CURS.map(([c, , k]) => [c, t(k)]), cur, c => setCur(id, c), t('asPrice'))}</div></div>
  {:else}
    <div class="as-f"><b>{t('asBarter')}<small>BARTER</small></b><p>{t('asBarterNote')}</p><p class="as-x">{t('asBarterX')}</p></div>
  {/if}
  <div class="as-f"><b>{t('asAvail')}<small>AVAILABILITY</small></b>
    <div class="ln"><span class="as-k">{t('asLL')}</span>
      <!-- svelte-ignore a11y_interactive_supports_focus -->
      <div class="as-fseg" role="radiogroup" aria-label={t('asLL')} onkeydown={llKey}>
        {#each [1, 2, 3, 4] as n (n)}<button type="button" role="radio" data-ll={n} aria-checked={ll === n} tabindex={ll === n || (ll > 4 && n === 4) ? 0 : -1} onclick={() => setLL(id, n)}>LL {n}</button>{/each}
      </div></div>
    {#if ll > 4}<p class="as-warn">{t('asLLBad', ll)}</p>{/if}
    <div class="ln"><span class="as-k">{t('asStock')}</span>{@render seg([[true, t('asUnl')], [false, t('asLim')]], inf, v => setUnl(id, v), t('asStock'))}</div>
    {#if !inf}<div class="ln"><span class="as-k">{t('asLeft')}</span><Num get={() => it.upd?.StackObjectsCount ?? 0} set={v => setStock(id, Number(v))} label={t('asLeft')} /></div>{/if}
    <div class="ln"><span class="as-k">{t('asBuy')}</span><Num get={() => it.upd?.BuyRestrictionMax ?? 0} set={v => setLimit(id, v === '' ? null : Number(v))} label={t('asBuy')} /><span class="as-dim">{t('asBuy0')}</span></div>
  </div>
  {#if box}<Box {it} />{:else if parts > 0}<div class="as-f"><p>{t('asParts', parts)}</p></div>{/if}
  <button class="as-del" type="button" data-act="del" onclick={() => remove(id)}>{t('asDel')}</button>
</div>

<style>
  .as-form{padding:6px 20px 24px}
  .as-f{padding:14px 0;border-bottom:1px solid var(--line)}
  .as-f>b{display:flex;align-items:center;gap:8px;margin-bottom:10px;font:600 13px/1 var(--f-zh);color:var(--fg)}
  .as-f>b small{font:600 8px/1 var(--f-mono);letter-spacing:.22em;color:var(--fg3)}
  .as-f p{margin:6px 0 0;font:12px/1.6 var(--f-zh);color:var(--fg3)}
  .as-f .as-x{font-size:11.5px}
  .ln{display:flex;align-items:center;gap:8px;flex-wrap:wrap}
  .ln+.ln{margin-top:10px}
  .as-k{width:72px;font:12px/1 var(--f-zh);color:var(--fg2)}
  .as-dim{flex:1;min-width:0;font:12px/1.5 var(--f-zh);color:var(--fg3)}
  .as-warn{color:var(--bad)!important}
  .as-fseg{display:flex;box-shadow:inset 0 0 0 1px var(--line3)}
  .as-fseg button{height:30px;padding:0 10px;font:600 11.5px/1 var(--f-zh);color:var(--fg2);white-space:nowrap;transition:background .2s,color .2s}
  .as-fseg button[aria-pressed="true"],.as-fseg button[aria-checked="true"]{background:var(--tag);color:var(--tag-ink)}
  .as-fseg button:not([aria-pressed="true"]):not([aria-checked="true"]):hover{color:var(--acc-hi)}
  .as-del{margin-top:16px;height:34px;padding:0 14px;box-shadow:inset 0 0 0 1px color-mix(in srgb,var(--bad) 55%,transparent);font:600 12.5px/1 var(--f-zh);color:var(--bad)}
  .as-del:hover{background:color-mix(in srgb,var(--bad) 10%,transparent)}
</style>
