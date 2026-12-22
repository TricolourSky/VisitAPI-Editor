<script>
  import { untrack } from 'svelte';
  import Rack from './Rack.svelte';
  import Pack from './Pack.svelte';
  import Book from './Book.svelte';
  import { cloth, load, save, foot } from './cloth.svelte.js';
  import { modLib, needPick, pickLib, switchLib, mt } from '../../shared/mods/modlib.svelte.js';
  import { acts } from '../../lib/shell.svelte.js';
  import { t } from './copy.js';

  let { hidden } = $props();
  acts.cloth = {save:() => save(), dirty:() => cloth.dirty, plate:'mod', foot};
  $effect(() => { modLib.gen; modLib.bots; untrack(load); });
  let asked = null;
  $effect(() => { const d = cloth.bd; if (!hidden && needPick(d) && asked !== d){ asked = d; queueMicrotask(() => pickLib(d)); } });
  const bd = $derived(cloth.bd);
</script>

<section class="page fr" {hidden} aria-label={t('nav_cloth')}>
  {#if !bd}
    <div class="fr-say"><span class="tag">SEC 02</span><b>{t('frLoading')}</b></div>
  {:else if !bd.ok}
    <div class="fr-say"><span class="tag">{needPick(bd) ? 'NO LIBRARY' : 'READ FAILED'}</span>
      <b>{needPick(bd) ? t('frNoLib') : t('frLoadFail', bd.error || '')}</b>
      <div class="fr-say-a">
        <button class="pbtn ink" type="button" onclick={() => needPick(bd) ? pickLib(bd) : switchLib()}>{mt('mr_pick')}<svg viewBox="0 0 24 12" aria-hidden="true"><path d="M1 6h21M17 1l5 5-5 5"/></svg></button>
        {#if !needPick(bd)}<button class="pbtn" type="button" onclick={load}>{t('frRetry')}</button>{/if}
      </div>
    </div>
  {:else}
    <Rack />
    {#if cloth.file}<Pack /><Book />{:else}<div class="fr-say low"><span class="tag">EMPTY</span><b>{t('frNoBots')}</b></div>{/if}
  {/if}
</section>

<style>
  .fr{display:grid;grid-template-rows:auto minmax(0,1fr);grid-template-columns:minmax(0,1fr) 404px;padding:0;overflow:hidden}
  .fr-say{grid-column:1/-1;grid-row:1/-1;align-self:center;justify-self:center;display:grid;justify-items:start;gap:16px;max-width:600px;padding:0 24px}
  .fr-say.low{grid-row:2}
  .fr-say b{font:600 17px/1.75 var(--f-zhs);letter-spacing:.1em;color:var(--fg)}
  .fr-say-a{display:flex;gap:10px}
  @media (max-width:1180px){.fr{grid-template-columns:minmax(0,1fr);grid-template-rows:auto auto auto;overflow:auto}}
</style>
