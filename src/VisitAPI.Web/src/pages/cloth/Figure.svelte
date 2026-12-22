<svelte:options runes />
<script>
  import { cloth } from './cloth.svelte.js';
  import { stateOf } from './rules.js';
  import { t } from './copy.js';

  const cls = k => stateOf(cloth.file, cloth.wear, k) + (cloth.tab === k ? ' on' : '');
  const pick = e => { const g = e.target.closest('g[data-part]'); if (g) cloth.tab = g.dataset.part; };
</script>

<div class="fr-fig">
  <!-- svelte-ignore a11y_click_events_have_key_events, a11y_no_static_element_interactions -->
  <svg viewBox="0 0 220 462" aria-hidden="true" onclick={pick}>
    <path class="sm" d="M110 100v122M74 222h72M66 120q44 10 88 0"/><path class="stand" d="M70 452h80"/>
    <g class={cls('head')} data-part="head"><title>{t('frP_head')}</title><ellipse class="pt" cx="110" cy="54" rx="27" ry="33"/></g>
    <g class={cls('body')} data-part="body"><title>{t('frP_body')}</title><path class="pt" d="M100 86h20v12q20 2 38 8l14 40-4 48-12-2-2-44q-4 32-6 74H74q-2-42-6-74l-2 44-12 2-4-48 14-40q18-6 38-8z"/></g>
    <g class={cls('hands')} data-part="hands"><title>{t('frP_hands')}</title><path class="pt" d="M54 194l12-2-6 50q2 14-10 20-10-2-10-14l4-6zM166 194l-12-2 6 50q-2 14 10 20 10-2 10-14l-4-6z"/></g>
    <g class={cls('feet')} data-part="feet"><title>{t('frP_feet')}</title><path class="pt" d="M74 222h72l4 40-10 162 4 14h-26l2-14-6-134h-8l-6 134 2 14H76l4-14-10-162z"/></g>
    <g class={cls('voice')} data-part="voice"><title>{t('frP_voice')}</title><path class="pt ring" d="M146 46q8 7 0 15M154 39q15 14 0 29M162 32q22 22 0 43"/><rect x="140" y="28" width="34" height="50" fill="transparent"/></g>
  </svg>
</div>

<style>
  .fr-fig{position:relative;z-index:1;width:220px;height:462px}
  .fr-fig svg{width:100%;height:100%;overflow:visible}
  .fr-fig g{cursor:pointer}
  .pt{fill:color-mix(in srgb,var(--plate) 70%,transparent);stroke:var(--fg3);stroke-width:1.4;stroke-dasharray:5 4;transition:fill .25s,stroke .25s}
  .pt.ring{fill:none}
  .own .pt{fill:color-mix(in srgb,var(--acc) 20%,var(--plate));stroke:var(--acc);stroke-dasharray:none}
  .bad .pt{fill:color-mix(in srgb,var(--bad) 16%,var(--plate));stroke:var(--bad);stroke-dasharray:none}
  .own .pt.ring,.bad .pt.ring{fill:none}
  .on .pt{stroke-width:2.4}
  g:hover .pt{stroke:var(--acc-hi)}
  .sm{fill:none;stroke:var(--line3);stroke-width:1;stroke-dasharray:2 3;pointer-events:none}
  .stand{fill:none;stroke:var(--fg3);stroke-width:1.6;pointer-events:none}
  @media (max-width:860px){.fr-fig{display:none}}
</style>
