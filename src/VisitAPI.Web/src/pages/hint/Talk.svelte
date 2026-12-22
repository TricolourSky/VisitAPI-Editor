<script>
  import { hs, need } from './hint.svelte.js';
  import { findTrader, same, traderWord } from './rules.js';
  import { t } from './copy.js';

  let { h } = $props();
  const traders = $derived(hs.bd.traders), tr = $derived(findTrader(traders, h.trader));
  const lostT = $derived(!!h.trader && !tr), lostN = $derived(!!h.node && !!tr && !tr.nodes.includes(h.node));
  const label = x => traders.filter(y => same(y.name, x.name)).length > 1 || !x.name ? (x.name || '?') + ' · …' + x.script.slice(-6) : x.name;
  function pickT(e){
    const x = traders.find(y => y.script === e.currentTarget.value); if (!x) return;
    h.trader = traderWord(traders, x);
    if (!x.nodes.includes(h.node)) h.node = null;
  }
  const pickN = e => { const v = e.currentTarget.value; if (v !== '@') h.node = v; };
</script>

<div class="hn-f top"><i class:red={need(h, 'trader')}>{t('hnTrader')}</i>
  <div>
    <select class="hn-inp" class:bad={need(h, 'trader') || lostT} data-f="trader" aria-label={t('hnTrader')} onchange={pickT}>
      {#if !tr}<option value="@" selected disabled={!lostT}>{lostT ? h.trader : t('hnPickT')}</option>{/if}
      {#each traders as x}<option value={x.script} selected={x === tr}>{label(x)}</option>{/each}
    </select>
    {#if lostT}<p class="hn-note red" data-miss="trader">{t('hnTMiss', h.trader)}</p>{:else if !traders.length}<p class="hn-note">{t('hnTNone')}</p>{/if}
  </div>
</div>
<div class="hn-f top"><i class:red={need(h, 'node')}>{t('hnNode')}</i>
  <div>
    <select class="hn-inp" class:bad={need(h, 'node') || lostN} data-f="node" aria-label={t('hnNode')} disabled={!tr && !h.node} onchange={pickN}>
      {#if !h.node || lostN || !tr}<option value="@" selected disabled={!h.node}>{h.node || t('hnPickN')}</option>{/if}
      {#each tr?.nodes || [] as n}<option value={n} selected={n === h.node}>{n}</option>{/each}
    </select>
    {#if lostN}<p class="hn-note red" data-miss="node">{t('hnNMiss', h.node)}</p>{/if}
  </div>
</div>
<p class="hn-note">{t('hnTalkD')}</p>
