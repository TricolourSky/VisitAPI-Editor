<script>
  import { as } from './assort.svelte.js';
  import { addPick } from './edit.js';
  import { llOf, roots } from './rules.js';
  import { go } from '../../lib/shell.svelte.js';
  import { t } from './copy.js';

  const none = $derived(as.only && !roots(as.sc).some(i => llOf(as.sc, i._id) === as.only));
</script>

<div class="as-bar">
  <span class="as-tabs"><b>▣ {t('asTrade')}</b><button type="button" title={t('asQuestD')} onclick={() => go('quest')}>◆ {t('asQuest')}</button><span>✦ {t('asSvc')}</span></span>
  {#if none}<em class="as-none-lv">{t('asNoLevel')}</em>{/if}
  <div class="as-seg" role="group" aria-label={t('asLL')}>
    {#each [0, 1, 2, 3, 4] as n (n)}<button type="button" data-lv={n} aria-pressed={as.only === n} onclick={() => { as.only = n; }}>{n ? 'LL' + n : t('asAll')}</button>{/each}
  </div>
  <button class="pbtn ink as-add" type="button" data-tour="a_add" onclick={addPick}>{t('asAdd')}</button>
</div>

<style>
  .as-bar{display:flex;align-items:center;gap:6px;margin-bottom:12px;padding-bottom:12px;border-bottom:1px solid var(--line2)}
  .as-tabs{display:flex;align-items:center;gap:16px;margin-right:auto;font:600 12.5px/1 var(--f-zh);color:var(--fg3)}
  .as-tabs b{color:var(--fg);box-shadow:0 2px 0 var(--acc)}
  .as-tabs button{font:inherit;color:var(--fg2);transition:color .2s}
  .as-tabs button:hover{color:var(--acc-hi)}
  .as-none-lv{margin-right:8px;font:12px/1 var(--f-zh);font-style:normal;color:var(--fg3)}
  .as-seg{display:flex;box-shadow:inset 0 0 0 1px var(--line3)}
  .as-seg button{height:34px;padding:0 11px;font:600 11.5px/1 var(--f-zh);letter-spacing:.06em;color:var(--fg2);transition:background .2s,color .2s}
  .as-seg button[aria-pressed="true"]{background:var(--tag);color:var(--tag-ink)}
  .as-seg button:not([aria-pressed="true"]):hover{color:var(--acc-hi)}
  .as-add{margin-left:6px}
  @media (max-width:860px){.as-bar{flex-wrap:wrap}}
</style>
