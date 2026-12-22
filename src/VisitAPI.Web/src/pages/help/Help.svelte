<script>
  import PageHead from '../../PageHead.svelte';
  import TourCard from './TourCard.svelte';
  import GuideCard from './GuideCard.svelte';
  import Body from './Body.svelte';
  import { acts } from '../../lib/shell.svelte.js';
  import { secNo, pad2 } from '../../lib/pages.js';
  import { t, COLS, ALL } from './copy.js';

  let { hidden } = $props();
  const open = $state(Object.fromEntries(COLS.flatMap(([, list]) => list.map((k, i) => [k, i === 0]))));
  const all = v => { for (const k in open) open[k] = v; };
  acts.help = {foot:() => t('gdFoot', ALL)};
</script>

<section class="page" {hidden} aria-label={t('nav_help')}>
  <PageHead no={secNo('help')} cap={'GUIDE · REF.G00–G' + ALL} title={t('nav_help')} sub={t('hp_lede')} />
  <TourCard />
  <section class="pcard gd-lead" data-tour="h_lead">
    <div class="pc-hd"><b>START HERE</b><small>{t('hp_lead')}</small><span>REF.G00</span></div>
    <Body html={t('hp_lead_b')} lead />
  </section>
  <div class="gd-bar">
    <small>REF.G01–G{ALL} · {t('gdFoot', ALL)}</small>
    <button class="pbtn" type="button" onclick={() => all(true)}>{t('hp_all_open')}</button>
    <button class="pbtn" type="button" onclick={() => all(false)}>{t('hp_all_shut')}</button>
  </div>
  <div class="gd-cols">
    {#each COLS as [head, list], c}
      <div class="gd-col">
        <h3>{t(head)}<i>{list.length}</i></h3>
        {#each list as k, i (k)}<GuideCard {k} no={pad2((c ? COLS[0][1].length : 0) + i + 1)} bind:open={open[k]} />{/each}
      </div>
    {/each}
  </div>
</section>

<style>
  .gd-lead{margin-bottom:22px;max-width:1560px}
  .gd-bar{display:flex;align-items:center;gap:8px;max-width:1560px;margin:0 0 14px}
  .gd-bar small{margin-right:auto;font:600 8.5px/1 var(--f-mono);letter-spacing:.22em;color:var(--fg3)}
  .gd-cols{display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:22px;align-items:start;max-width:1560px}
  .gd-col{min-width:0}
  .gd-col h3{display:flex;align-items:center;gap:10px;margin:0 0 12px;font:600 15px/1 var(--f-zhs);letter-spacing:.3em;color:var(--fg)}
  .gd-col h3 i{padding:3px 6px;box-shadow:inset 0 0 0 1px var(--line3);font:600 9px/1 var(--f-mono);font-style:normal;letter-spacing:.1em;color:var(--fg3)}
  @media (max-width:1180px){.gd-cols{grid-template-columns:minmax(0,1fr)}}
  @media (max-width:860px){.gd-bar{flex-wrap:wrap}}
</style>
