<svelte:options runes />
<script>
  import { startTour } from '../../lib/shell.svelte.js';
  import { pad2 } from '../../lib/pages.js';
  import { t, STOPS } from './copy.js';
</script>

<section class="pcard gd-tour" aria-label={t('tour')}>
  <div class="gt-no"><b>{pad2(STOPS.length)}</b><small>{t('gdStops')}</small></div>
  <div class="gt-tx">
    <div class="pc-hd"><b>TOUR</b><small>{t('tour')}</small><span>REF.T000</span></div>
    <p>{t('gdTourD')}</p>
    <ol class="gt-stops">
      {#each STOPS as s, i}<li><i class="xs"></i><em>{pad2(i + 1)}</em>{t('tg_' + s)}</li>{/each}
    </ol>
  </div>
  <button class="pbtn ink" type="button" data-tour="h_again" onclick={() => startTour('dlg')}>{t('tr_restart')}<svg viewBox="0 0 24 12" aria-hidden="true"><path d="M1 6h21M17 1l5 5-5 5"/></svg></button>
</section>

<style>
  .gd-tour{display:flex;align-items:center;gap:28px;margin-bottom:18px;padding:18px 24px 18px 22px;max-width:1560px}
  .gt-no{flex:none;display:grid;justify-items:center;gap:8px;padding-right:26px;border-right:1px solid var(--line2)}
  .gt-no b{font:400 64px/.8 var(--f-serif);background:var(--grad);-webkit-background-clip:text;background-clip:text;color:transparent}
  .gt-no small{font:600 8.5px/1 var(--f-mono);letter-spacing:.24em;color:var(--fg3)}
  .gt-tx{flex:1;min-width:0}
  .gt-tx .pc-hd{padding-bottom:10px}
  .gt-tx p{margin:12px 0 0;font:13px/1.7 var(--f-zh);color:var(--fg2)}
  .gt-stops{display:flex;flex-wrap:wrap;gap:8px 20px;margin:12px 0 0;padding:0;list-style:none}
  .gt-stops li{display:flex;align-items:center;gap:7px;font:500 12px/1 var(--f-zh);color:var(--fg)}
  .gt-stops .xs{width:8px;height:8px;color:var(--acc)}
  .gt-stops em{font:600 9px/1 var(--f-mono);font-style:normal;letter-spacing:.1em;color:var(--fg3)}
  @media (max-width:860px){.gd-tour{flex-wrap:wrap}.gt-no{border-right:0;padding-right:0}}
</style>
