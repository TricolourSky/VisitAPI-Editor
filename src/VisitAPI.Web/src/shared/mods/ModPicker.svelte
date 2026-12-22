<script>
  import { untrack } from 'svelte';
  import { t } from '../../lib/i18n.js';
  import { mt } from './copy.js';

  let { d, done } = $props();
  function modWhat(f){
    const p = [];
    if (f.bots) p.push(mt('mr_n_bots', f.bots));
    if (f.assorts) p.push(mt('mr_n_assort', f.assorts));
    if (f.looks) p.push(mt('mr_n_looks'));
    return p.join(' · ');
  }
  const modGuess = d => d.found?.length ? d.found[0].path : d.eft ? d.eft + '\\SPT_Runtime\\user\\mods\\' : '';
  const found = $derived(d.found || []);
  let path = $state(untrack(() => modGuess(d))), inp = $state();
  $effect(() => { inp?.focus(); inp?.select(); });
  const key = e => { if (e.key === 'Enter'){ e.preventDefault(); done(path); } };
</script>

<svelte:window onkeydown={e => { if (e.key === 'Escape') done(null); }} />
<!-- svelte-ignore a11y_no_static_element_interactions -->
<div class="mp-veil" onmousedown={e => { if (e.target === e.currentTarget) done(null); }}>
  <div class="mp pcard" role="dialog" aria-modal="true" aria-labelledby="mpT">
    <div class="pc-hd"><b>LIBRARY</b><small id="mpT">{mt('mr_title')}</small><span>REF.M000</span></div>
    <p class="mp-lede">{found.length ? mt('mr_found', found.length) : mt('mr_none')}</p>
    {#if found.length}
      <div class="mp-list">
        {#each found as f (f.path)}
          <button class="mp-row" type="button" onclick={() => done(f.path)}><b>{f.mod}</b><i>{modWhat(f)}</i><span>{f.path}</span></button>
        {/each}
      </div>
    {/if}
    <p class="mp-own">{mt('mr_own')}</p>
    <input class="mp-in" bind:this={inp} bind:value={path} onkeydown={key} spellcheck="false" autocomplete="off" aria-label={mt('mr_own')} />
    <div class="mp-acts">
      <button class="pbtn" type="button" onclick={() => done(null)}>{t('cancel')}</button>
      <button class="pbtn ink" type="button" onclick={() => done(path)}>{t('ok')}</button>
    </div>
  </div>
</div>

<style>
  .mp-veil{position:absolute;inset:0;z-index:60;display:grid;place-items:center;padding:24px;background:var(--veil)}
  :global(.motion) .mp-veil{animation:mpFade .25s ease both}
  @keyframes mpFade{from{opacity:0}}
  .mp{width:min(600px,100%);max-height:calc(100% - 20px);overflow:auto;padding-bottom:16px}
  .mp-lede{margin:14px 0 10px;font:13px/1.75 var(--f-zh);color:var(--fg)}
  .mp-list{display:grid;gap:6px;max-height:300px;overflow:auto;padding:2px}
  .mp-row{display:grid;gap:5px;width:100%;padding:10px 12px;text-align:left;background:var(--paper);box-shadow:0 0 0 1px var(--line2);transition:box-shadow .2s}
  .mp-row:hover{box-shadow:0 0 0 1px var(--acc),inset 3px 0 0 var(--acc)}
  .mp-row b{font:600 14px/1.2 var(--f-zhs);letter-spacing:.06em;color:var(--fg)}
  .mp-row i{font:600 9.5px/1.4 var(--f-mono);font-style:normal;letter-spacing:.08em;color:var(--acc-hi)}
  .mp-row span{font:500 10.5px/1.4 var(--f-mono);color:var(--fg3);white-space:nowrap;overflow:hidden;text-overflow:ellipsis}
  .mp-own{margin:14px 0 6px;font:12px/1.6 var(--f-zh);color:var(--fg3)}
  .mp-in{display:block;width:100%;height:34px;padding:0 10px;background:var(--paper);border:1px solid var(--line2);color:var(--fg);font:500 12px/1 var(--f-mono);outline:none}
  .mp-in:focus{border-color:var(--acc)}
  .mp-acts{display:flex;justify-content:flex-end;gap:10px;margin-top:16px}
</style>
