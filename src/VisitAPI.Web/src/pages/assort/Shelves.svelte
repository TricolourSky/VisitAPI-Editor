<script>
  import { as, open, traderName } from './assort.svelte.js';
  import { keyOf, roots, schemeOf } from './rules.js';
  import { t } from './copy.js';

  let { btn, onclose } = $props();
  let card = $state();
  const away = e => { if (!card?.contains(e.target) && !btn?.contains(e.target)) onclose(); };
  const pick = k => { open(k); onclose(); };
</script>

<svelte:window onkeydown={e => { if (e.key === 'Escape') onclose(); }} onpointerdown={away} />
<div class="as-shelves" bind:this={card} role="dialog" aria-label={t('asSwitch')}>
  <div class="as-shh"><b>SHELVES</b><small>{t('asShelves')}</small><span>{as.bd.schemes.length}</span></div>
  {#each as.bd.schemes as s (keyOf(s))}
    {@const k = keyOf(s)}
    <button class="as-shr" class:on={k === as.cur} type="button" data-shelf={k} onclick={() => pick(k)}>
      <b>{traderName(s.trader) || s.trader || t('asNoTrader')}</b><i>{s.file} · {t('asGoods', roots(schemeOf(as.bd, k)).length)}</i></button>
  {/each}
</div>

<style>
  .as-shelves{position:absolute;z-index:6;left:114px;top:100%;margin-top:-6px;width:min(460px,calc(100% - 114px));max-height:360px;overflow:auto;padding:0 0 6px;
    background:var(--plate);box-shadow:0 0 0 1px var(--line3),0 22px 50px var(--sh)}
  :global(.motion) .as-shelves{animation:asIn .3s var(--ease) both}
  @keyframes asIn{from{opacity:0;transform:translateY(-6px)}}
  .as-shh{display:flex;align-items:center;gap:10px;height:36px;padding:0 14px;border-bottom:1px solid var(--line2)}
  .as-shh b{display:flex;align-items:center;gap:7px;font:700 8.5px/1 var(--f-mono);letter-spacing:.24em}
  .as-shh b::before{content:"";width:7px;height:7px;background:var(--acc)}
  .as-shh small{font:500 11px/1 var(--f-zhs);letter-spacing:.2em;color:var(--fg2)}
  .as-shh span{margin-left:auto;font:600 9px/1 var(--f-mono);color:var(--fg3)}
  .as-shr{display:grid;gap:4px;width:100%;padding:9px 14px;text-align:left;border-bottom:1px dashed var(--line)}
  .as-shr:hover{background:var(--ink2)}
  .as-shr.on{box-shadow:inset 3px 0 0 var(--acc)}
  .as-shr b{font:600 13px/1.3 var(--f-zh);color:var(--fg)}
  .as-shr i{font:500 10.5px/1.3 var(--f-mono);font-style:normal;color:var(--fg3)}
</style>
