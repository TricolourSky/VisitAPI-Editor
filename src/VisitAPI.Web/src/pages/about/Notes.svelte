<script>
  import Kick from './Kick.svelte';
  import { t } from './copy.js';

  let open = $state(0);
</script>

<Kick main={t('mzNotes')} cap="REF.N001" />
{#each [1, 2, 3, 4] as n}
  <div class="mz-note">
    <button type="button" aria-expanded={open === n} onclick={() => { open = open === n ? 0 : n; }}>
      <sup>{n}</sup><span class="k"><em>{t('mzN' + n + 'k')}</em><b>{t('mzN' + n)}</b></span><span class="s">{t('mzN' + n + 's')}</span>
    </button>
    {#if open === n}<p class="x">{t('mzN' + n + 'x')}</p>{/if}
  </div>
{/each}

<style>
  .mz-note{padding:10px 0;border-top:1px solid var(--line2)}
  button{display:grid;grid-template-columns:26px 1fr;gap:4px 8px;width:100%;text-align:left}
  sup{grid-row:span 2;font:400 26px/1 var(--f-serif);color:var(--acc)}
  .k{display:flex;align-items:center;gap:8px;font:13px/1.4 var(--f-zh);color:var(--fg)}
  .k em{flex:none;padding:2px 6px;background:var(--tag);font:700 9.5px/1.3 var(--f-zh);font-style:normal;color:var(--tag-ink)}
  .k b{font-weight:700}
  button:hover .k b{color:var(--acc-hi)}
  .s{font:12px/1.6 var(--f-zh);color:var(--fg3)}
  .x{margin:8px 0 0 34px;padding:10px 12px;background:var(--ink2);font:12px/1.75 var(--f-zh);color:var(--fg2)}
</style>
