<script>
  import { untrack } from 'svelte';
  import Sign from './Sign.svelte';
  import Bar from './Bar.svelte';
  import Wall from './Wall.svelte';
  import Notes from './Notes.svelte';
  import Side from './Side.svelte';
  import ItemPicker from '../../shared/items/ItemPicker.svelte';
  import { as, load, save, foot } from './assort.svelte.js';
  import { modLib, needPick, pickLib, switchLib, mt } from '../../shared/mods/modlib.svelte.js';
  import { acts } from '../../lib/shell.svelte.js';
  import { secNo } from '../../lib/pages.js';
  import { t } from './copy.js';

  let { hidden } = $props();
  acts.assort = {save:() => save(), dirty:() => as.dirty, plate:'mod', foot};
  $effect(() => { modLib.gen; modLib.assort; untrack(load); });
  let asked = null;
  $effect(() => { const d = as.bd; if (!hidden && needPick(d) && asked !== d){ asked = d; queueMicrotask(() => pickLib(d)); } });
  const bd = $derived(as.bd);
</script>

<section class="page as" {hidden} aria-label={t('nav_assort')}>
  {#if !bd}
    <div class="as-say"><span class="tag">SEC {secNo('assort')}</span><b>{t('asLoading')}</b></div>
  {:else if !bd.ok}
    <div class="as-say"><span class="tag">{needPick(bd) ? 'NO LIBRARY' : 'READ FAILED'}</span>
      <b>{needPick(bd) ? t('asNoLib') : t('asLoadFail', bd.error || '')}</b>
      <div class="as-say-a">
        <button class="pbtn ink" type="button" onclick={() => needPick(bd) ? pickLib(bd) : switchLib()}>{mt('mr_pick')}<svg viewBox="0 0 24 12" aria-hidden="true"><path d="M1 6h21M17 1l5 5-5 5"/></svg></button>
        {#if !needPick(bd)}<button class="pbtn" type="button" onclick={load}>{t('asRetry')}</button>{/if}
      </div>
    </div>
  {:else if !as.sc}
    <div class="as-say"><span class="tag">NO SHELF</span><b>{t('asNoShelf')}</b></div>
  {:else}
    <div class="as-main"><Sign /><Bar /><div class="as-floor"><Wall /><Notes /></div></div>
    <Side />
  {/if}
  <ItemPicker page="assort" />
</section>

<style>
  .as{display:grid;grid-template-columns:minmax(0,1fr) 384px;padding:0;overflow:hidden}
  .as-main{position:relative;min-width:0;min-height:0;overflow:auto;padding:22px 30px 34px 52px}
  .as-floor{display:flex;flex-wrap:wrap;align-items:flex-start;gap:26px 34px}
  .as-say{grid-column:1/-1;align-self:center;justify-self:center;display:grid;justify-items:start;gap:16px;max-width:600px;padding:0 24px}
  .as-say b{font:600 17px/1.75 var(--f-zhs);letter-spacing:.1em;color:var(--fg)}
  .as-say-a{display:flex;gap:10px}
  @media (max-width:1180px){.as{grid-template-columns:minmax(0,1fr);overflow:auto}.as-main{overflow:visible}}
  @media (max-width:860px){.as-main{padding:18px 12px 24px}}
</style>
