<script>
  import { untrack } from 'svelte';
  import Head from './Head.svelte';
  import Line from './Line.svelte';
  import Bad from './Bad.svelte';
  import Checks from './Checks.svelte';
  import Side from './Side.svelte';
  import { hs, load, save, foot } from './hint.svelte.js';
  import { KINDS } from './rules.js';
  import { acts, go } from '../../lib/shell.svelte.js';
  import { secNo } from '../../lib/pages.js';
  import { t } from './copy.js';

  let { hidden } = $props();
  acts.hint = {save:() => save(), dirty:() => hs.dirty, foot, plate:'pack', reload:() => load()};
  $effect(() => { if (!hidden) untrack(() => load(!!hs.bd)); });
  const bd = $derived(hs.bd), noLib = $derived(bd?.error === 'no_quest_db');
</script>

<section class="page hn" {hidden} aria-label={t('nav_hint')}>
  {#if !bd}
    <div class="hn-say"><span class="tag">SEC {secNo('hint')}</span><b>{t('hnLoading')}</b></div>
  {:else if !bd.ok}
    <div class="hn-say"><span class="tag">{noLib ? 'NO LIBRARY' : 'READ FAILED'}</span>
      <b>{noLib ? t('hnNoLib') : t('hnLoadFail', bd.error || '')}</b>
      <div class="hn-say-a">
        {#if noLib}<button class="pbtn ink" type="button" onclick={() => go('quest')}>{t('hnGoQuest')}<svg viewBox="0 0 24 12" aria-hidden="true"><path d="M1 6h21M17 1l5 5-5 5"/></svg></button>
        {:else}<button class="pbtn" type="button" onclick={() => load()}>{t('hnRetry')}</button>{/if}
      </div>
    </div>
  {:else}
    <div class="hn-main">
      <Head />
      {#if !hs.rows.length}<p class="hn-empty">{t('hnEmpty')}</p>{/if}
      <div class="hn-wall">{#each KINDS as k (k)}<Line kind={k} />{/each}</div>
      {#if hs.bad.length}<Bad />{/if}
      <Checks />
    </div>
    <Side />
  {/if}
</section>

<style>
  .hn{display:grid;grid-template-columns:minmax(0,1fr) clamp(430px,29vw,560px);padding:0;overflow:hidden}
  .hn-main{position:relative;min-width:0;min-height:0;overflow:auto;padding:22px 30px 34px 52px}
  .hn-wall{background-image:repeating-linear-gradient(0deg,rgba(var(--acc-rgb),.03) 0 1px,transparent 1px 4px),repeating-linear-gradient(90deg,rgba(var(--acc-rgb),.025) 0 1px,transparent 1px 4px);
    border-bottom:1px solid var(--line)}
  .hn-empty{margin:0 0 14px;padding:9px 12px;border-left:2px solid var(--acc);background:rgba(var(--acc-rgb),.07);font:12.5px/1.6 var(--f-zh);color:var(--fg2)}
  .hn-say{grid-column:1/-1;align-self:center;justify-self:center;display:grid;justify-items:start;gap:16px;max-width:600px;padding:0 24px}
  .hn-say b{font:600 17px/1.75 var(--f-zhs);letter-spacing:.1em;color:var(--fg)}
  .hn-say-a{display:flex;gap:10px}
  @media (max-width:1180px){.hn{grid-template-columns:minmax(0,1fr);overflow:auto}.hn-main{overflow:visible}}
  @media (max-width:860px){.hn-main{padding:18px 12px 24px}}
</style>
