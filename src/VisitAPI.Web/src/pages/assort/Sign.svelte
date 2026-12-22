<script>
  import Shelves from './Shelves.svelte';
  import { as, avUrl, traderName } from './assort.svelte.js';
  import { ROMAN, llOf, modName, refOf, roots, short, symOf, totals } from './rules.js';
  import { load as loadQuests } from '../../shared/quest/index.js';
  import { secNo } from '../../lib/pages.js';
  import { t } from './copy.js';

  loadQuests();
  let open = $state(false), btn = $state();
  const ref = $derived(refOf(as.bd, as.cur) || {}), id = $derived(ref.trader || ''), name = $derived(traderName(id));
  const mono = $derived(name ? name.replace(/\s+/g, '').slice(0, /[㐀-鿿]/.test(name) ? 2 : 3).toUpperCase() : '—');
  const rs = $derived(roots(as.sc)), top = $derived(Math.min(4, Math.max(0, ...rs.map(i => llOf(as.sc, i._id)))));
  const tot = $derived(totals(as.sc));
  const sum = $derived(Object.entries(tot.sum).map(([c, v]) => symOf(c) + ' ' + short(v)).join(' · ') || '—');
</script>

<header class="as-sign">
  <div class="as-mono" aria-hidden="true"><span>{mono}</span>
    {#if id && !as.avBad[id]}<img src={avUrl(id)} alt="" onerror={() => { as.avBad[id] = true; }} />{/if}</div>
  <div class="as-who">
    <div class="as-k"><span class="tag">SEC {secNo('assort')}</span><span class="tag-sub">TRADER · {t('nav_assort')}</span></div>
    <div class="as-nm"><h2 title={id}>{name || (id ? id.slice(0, 4) + '…' + id.slice(-4) : t('asNoTrader'))}</h2>
      <button class="as-swb" bind:this={btn} type="button" data-tour="a_who" aria-expanded={open} onclick={() => { open = !open; }}>{t('asSwitch')}<i>{as.bd.schemes.length}</i></button></div>
    <code>{(id || t('asNoTrader')) + ' · ' + ref.file + ' · MOD ' + modName(as.bd.dir)}</code>
    <div class="as-ll" title={t('asLL')}>{#each [1, 2, 3, 4] as n (n)}<i class:on={n <= top}></i>{/each}<b>{ROMAN[top]}</b></div>
  </div>
  <div class="as-sum"><small>{t('asValue')}</small><b>{sum}</b><span>{t('asItems', rs.length)} · {t('asBarterN', tot.barter)}</span></div>
  {#if open}<Shelves {btn} onclose={() => { open = false; }} />{/if}
</header>

<style>
  .as-sign{position:relative;display:flex;align-items:stretch;gap:22px;margin-bottom:18px}
  .as-mono{position:relative;flex:none;display:grid;place-items:center;width:92px;height:92px;overflow:hidden;background:var(--tag);color:var(--tag-ink);
    font:italic 400 30px/1 var(--f-serif);letter-spacing:.04em;box-shadow:6px 6px 0 var(--acc)}
  .as-mono img{position:absolute;inset:0;width:100%;height:100%;object-fit:cover}
  .as-who{flex:1;min-width:0;display:grid;align-content:space-between;gap:6px;padding:2px 0}
  .as-k{display:flex;align-items:center}
  .as-nm{display:flex;align-items:center;gap:14px;min-width:0}
  .as-nm h2{min-width:0;margin:0;font:600 40px/1 var(--f-zhs);letter-spacing:.24em;color:var(--fg);white-space:nowrap;overflow:hidden;text-overflow:ellipsis}
  .as-swb{flex:none;display:flex;align-items:center;gap:8px;height:28px;padding:0 10px;box-shadow:inset 0 0 0 1px var(--line3);font:600 12px/1 var(--f-zh);color:var(--fg2);transition:box-shadow .2s,color .2s}
  .as-swb i{font:600 9px/1 var(--f-mono);font-style:normal;color:var(--fg3)}
  .as-swb:hover,.as-swb[aria-expanded="true"]{color:var(--acc-hi);box-shadow:inset 0 0 0 1px var(--acc)}
  .as-who code{font:500 11px/1.4 var(--f-mono);color:var(--fg3);overflow-wrap:anywhere}
  .as-ll{display:flex;align-items:center;gap:4px}
  .as-ll i{width:26px;height:6px;background:var(--line2)}
  .as-ll i.on{background:var(--acc)}
  .as-ll b{margin-left:8px;font:400 22px/1 var(--f-serif);color:var(--fg)}
  .as-sum{flex:none;display:grid;align-content:space-between;justify-items:end;gap:8px;padding:2px 0;text-align:right}
  .as-sum b{font:400 34px/1 var(--f-serif);color:var(--fg);white-space:nowrap}
  .as-sum small{font:600 8.5px/1 var(--f-mono);letter-spacing:.18em;color:var(--fg3)}
  .as-sum span{font:500 11.5px/1.4 var(--f-mono);color:var(--fg2)}
  @media (max-width:860px){.as-sign{flex-wrap:wrap}.as-sum{justify-items:start;text-align:left}}
</style>
