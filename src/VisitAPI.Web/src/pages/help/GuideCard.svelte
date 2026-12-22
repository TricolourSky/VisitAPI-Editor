<script>
  import Body from './Body.svelte';
  import { t } from './copy.js';
  let { k, no, open = $bindable(false) } = $props();
</script>

<details class="gd-card" data-tour={no === '01' ? 'h_card' : null} bind:open>
  <summary title={t('hp_tip')}><b>{t(k)}</b><span>REF.G{no}</span></summary>
  <Body html={t(k + '_b')} />
</details>

<style>
  .gd-card{margin:0 0 10px;background:var(--plate);box-shadow:0 0 0 1px var(--line2);transition:box-shadow .2s}
  .gd-card[open]{box-shadow:0 0 0 1px var(--line3),0 12px 28px var(--sh)}
  summary{display:flex;align-items:center;gap:12px;padding:13px 16px;cursor:pointer;list-style:none}
  summary::-webkit-details-marker{display:none}
  summary::before{content:"";flex:none;width:9px;height:9px;color:var(--fg3);transform:rotate(45deg);transition:transform .25s var(--ease),color .2s;
    background:linear-gradient(currentColor,currentColor) center/100% 1.6px no-repeat,linear-gradient(currentColor,currentColor) center/1.6px 100% no-repeat}
  .gd-card[open] summary::before{transform:none;color:var(--acc)}
  summary b{flex:1;min-width:0;font:600 14px/1.45 var(--f-zh);color:var(--fg)}
  summary span{flex:none;font:600 8.5px/1 var(--f-mono);letter-spacing:.2em;color:var(--fg3)}
  summary:hover b{color:var(--acc-hi)}
</style>
