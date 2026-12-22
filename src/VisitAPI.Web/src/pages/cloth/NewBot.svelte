<script>
  import { cloth, addBot } from './cloth.svelte.js';
  import { newBotCheck, typesLeft } from './rules.js';
  import { t } from './copy.js';

  let { onclose } = $props();
  const left = $derived(typesLeft(cloth.bd));
  let v = $state(typesLeft(cloth.bd)[0] || ''), err = $state(''), inp = $state();
  $effect(() => { inp?.focus(); inp?.select(); });
  function add(){
    const r = newBotCheck(cloth.bd, v);
    err = r.err ? t(r.err, r.name || '—') : '';
    if (err){ v = r.name; inp?.focus(); return; }
    addBot(r.name); onclose();
  }
  const key = e => { if (e.key === 'Enter'){ e.preventDefault(); add(); } else if (e.key === 'Escape') onclose(); };
</script>

<div class="fr-new" role="group" aria-label={t('frNew')}>
  {#if !cloth.bd.botTypes?.length}<span>{t('frNewNoTypes')}</span>
  {:else if !left.length}<span>{t('frNewAll')}</span>
  {:else}
    <span>{t('frNewQ', left.length)}</span>
    <input bind:this={inp} bind:value={v} list="frTypes" onkeydown={key} aria-label={t('frNew')} spellcheck="false" autocomplete="off" />
    <datalist id="frTypes">{#each left as k (k)}<option value={k}></option>{/each}</datalist>
    <button class="pbtn ink" type="button" onclick={add}>{t('frNewGo')}</button>
  {/if}
  {#if err}<em>{err}</em>{/if}
</div>

<style>
  .fr-new{position:absolute;z-index:3;top:100px;right:28px;display:flex;flex-wrap:wrap;align-items:center;gap:8px;max-width:560px;padding:10px 12px;background:var(--plate);box-shadow:0 0 0 1px var(--line3),0 14px 30px var(--sh)}
  :global(.motion) .fr-new{animation:frIn .3s var(--ease) both}
  @keyframes frIn{from{opacity:0;transform:translateY(-6px)}}
  .fr-new span{font:12px/1.4 var(--f-zh);color:var(--fg2);max-width:260px}
  .fr-new input{width:170px;height:32px;padding:0 10px;border:0;box-shadow:inset 0 0 0 1px var(--line3);background:var(--paper);font:500 12.5px/1 var(--f-mono);color:var(--fg);outline:0}
  .fr-new input:focus{box-shadow:inset 0 0 0 1px var(--acc)}
  .fr-new em{flex-basis:100%;font:12px/1.5 var(--f-zh);font-style:normal;color:var(--bad)}
</style>
