<script>
  import Label from './Label.svelte';
  import Form from './Form.svelte';
  import { as, itemOf } from './assort.svelte.js';
  import { addPick } from './edit.js';
  import { t } from './copy.js';

  const it = $derived(as.sel ? itemOf(as.sel) : null);
</script>

<aside class="as-side" data-tour="a_par" aria-label={t('asLabel')}>
  <div class="as-sh"><b>{t('asLabel')}</b><small>{t('asLabelSub')}</small></div>
  {#if it}
    {#key as.sel}<Label {it} /><Form {it} />{/key}
  {:else}
    <div class="as-none"><b>{t('asNone')}</b><span>{t('asNoneD')}</span><button class="pbtn ink" type="button" onclick={addPick}>{t('asAdd')}</button></div>
  {/if}
</aside>

<style>
  .as-side{display:flex;flex-direction:column;min-height:0;overflow:auto;border-left:1px solid var(--line2);background:color-mix(in srgb,var(--plate) 74%,transparent)}
  .as-sh{display:flex;align-items:center;gap:10px;padding:20px 20px 0}
  .as-sh b{display:flex;align-items:center;gap:7px;font:700 8.5px/1 var(--f-mono);letter-spacing:.24em}
  .as-sh b::before{content:"";width:7px;height:7px;background:var(--acc)}
  .as-sh small{font:500 11px/1 var(--f-zhs);letter-spacing:.24em;color:var(--fg2)}
  .as-none{display:grid;justify-items:center;gap:12px;margin:30px 20px;padding:36px 16px;text-align:center;outline:1px dashed var(--line3);outline-offset:-1px}
  .as-none b{font:600 15px/1.3 var(--f-zhs);letter-spacing:.2em;color:var(--fg2)}
  .as-none span{font:12.5px/1.6 var(--f-zh);color:var(--fg3)}
  @media (max-width:1180px){.as-side{border-left:0;border-top:1px solid var(--line2);overflow:visible}}
</style>
