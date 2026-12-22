<script>
  import { shell } from './lib/shell.svelte.js';
  import { t } from './lib/i18n.js';

  const d = $derived(shell.dialog);
  let value = $state(''), inp = $state(), okb = $state();
  $effect(() => { if (d){ value = d.input ?? ''; queueMicrotask(() => (inp || okb)?.focus()); } });
  const ok = () => d.done(d.input != null ? value : true);
  const no = () => d.done(null);
  function key(e){
    if (!d) return;
    if (e.key === 'Escape' && !d.noCancel) no();
    else if (e.key === 'Enter' && e.target === inp){ e.preventDefault(); ok(); }
  }
</script>

<svelte:window onkeydown={key} />
{#if d}
  <div class="dlg-veil">
    <div class="dlg pcard" role="dialog" aria-modal="true" aria-labelledby="dlgT">
      <div class="pc-hd"><b id="dlgT">{d.title || 'VISITAPI EDITOR'}</b></div>
      <p class="dlg-msg">{d.msg}</p>
      {#if d.input != null}<input class="dlg-in" bind:this={inp} bind:value spellcheck="false" />{/if}
      <div class="dlg-acts">
        {#if !d.noCancel}<button class="pbtn" type="button" onclick={no}>{d.cancel || t('cancel')}</button>{/if}
        <button class="pbtn ink" class:danger={d.danger} type="button" bind:this={okb} onclick={ok}>{d.ok || t('ok')}</button>
      </div>
    </div>
  </div>
{/if}

<style>
  .dlg-veil{position:absolute;inset:0;z-index:60;display:grid;place-items:center;padding:24px;background:var(--veil)}
  :global(.motion) .dlg-veil{animation:dlgFade .25s ease both}
  @keyframes dlgFade{from{opacity:0}}
  .dlg{width:min(480px,100%);padding-bottom:16px}
  /* 话太长（导入时没拷进来的素材整张清单）在卡里滚，别把卡撑出窗口、把唯一能关它的按钮挤到外面 */
  .dlg-msg{margin:14px 0 4px;max-height:56vh;overflow-y:auto;font:13.5px/1.75 var(--f-zh);color:var(--fg);white-space:pre-wrap;overflow-wrap:anywhere}
  .dlg-in{display:block;width:100%;height:34px;margin-top:10px;padding:0 10px;background:var(--paper);border:1px solid var(--line2);color:var(--fg);font:13px/1 var(--f-ui);outline:none}
  .dlg-in:focus{border-color:var(--acc)}
  .dlg-acts{display:flex;justify-content:flex-end;gap:10px;margin-top:16px}
  .pbtn.danger{background:var(--bad)}
</style>
