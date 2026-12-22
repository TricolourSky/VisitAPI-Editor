<script>
  import { untrack } from 'svelte';
  import { Q, load, linksRescan } from '../../shared/quest/index.js';
  import ItemPicker from '../../shared/items/ItemPicker.svelte';
  import { acts } from '../../lib/shell.svelte.js';
  import { M, closeMenu } from './menu.svelte.js';
  import { P, saveLibAndBuild, libReload } from './page.svelte.js';
  import Sheets from './Sheets.svelte';
  import Chain from './Chain.svelte';
  import RootPane from './RootPane.svelte';
  import EmptyPane from './EmptyPane.svelte';
  import ImgPick from './ImgPick.svelte';
  import { barDrag } from '../chapter/pan.svelte.js';
  import { t } from './copy.js';

  let { hidden } = $props();
  let pg = $state();
  const foot = () => {
    if (!Q.db?.ok) return '';
    const iss = (Q.rev, Q.db.issues || []);
    return t('woFoot', Object.keys(Q.db.quests).length, iss.filter(x => x.level === 'err').length, iss.filter(x => x.level !== 'err').length)
      + (Q.dirty ? ' · ' + t('unsaved') : Q.said ? ' · ' + t(Q.said) : '');
  };
  acts.quest = {save:saveLibAndBuild, dirty:() => Q.dirty, plate:'pack', foot, reload:libReload};
  $effect(() => { if (!hidden && !Q.db) load(); });
  $effect(() => { if (!hidden) untrack(linksRescan); });
  const vdrag = e => barDrag(e, pg, '.wo-main', 360, 300, w => { P.split = w; });
</script>

<svelte:window onkeydown={e => { if (!hidden && e.key === 'Escape' && M.at) closeMenu(); }} />
<section class="page pq" {hidden} bind:this={pg} aria-label={t('nav_quest')}>
  {#if !Q.db}<p class="wo-wait">{t('q_load')}</p>
  {:else if !Q.db.ok}<RootPane />
  {:else if !Q.cur}<EmptyPane />
  {:else}
    <div class="wo-main" style:flex-basis={P.split ? P.split + 'px' : null}><Sheets /></div>
    <!-- svelte-ignore a11y_no_static_element_interactions -->
    <div class="vsplit" title={t('woDragV')} onpointerdown={vdrag}></div>
    <Chain />
  {/if}
  <ItemPicker page="quest" />
  <ImgPick />
</section>

<style>
  .pq{display:flex;align-items:stretch;padding:0;overflow:hidden}
  .pq>:global(.wo-form){flex:1 1 100%}
  .wo-main{flex:0 0 52%;display:flex;flex-direction:column;min-width:0;min-height:0}
  .wo-wait{flex:1;margin:40px;font:13px/1.6 var(--f-zh);color:var(--fg3)}
  .vsplit{flex:none;width:10px;display:grid;place-items:center;cursor:ew-resize;touch-action:none}
  .vsplit::after{content:"";width:8px;height:56px;box-shadow:0 2px 6px var(--sh);transition:filter .2s;
    background:repeating-linear-gradient(180deg,transparent 0 3px,var(--slate) 3px 5px) 2px 0/1px 100% no-repeat,repeating-linear-gradient(180deg,transparent 0 3px,var(--slate) 3px 5px) 5px 0/1px 100% no-repeat,var(--strap)}
  .vsplit:hover::after{filter:brightness(1.5)}
  @media (max-width:1180px){.pq{flex-direction:column;overflow:auto}.wo-main{flex:none;min-height:560px}.vsplit{display:none}}
</style>
