<script>
  import { dlg, select } from '../lib/dialogue.svelte.js';
  import { laneName } from '../lib/route.js';
  import { addNode } from '../lib/dlgedit.js';
  import { pad2 } from '../lib/pages.js';
  import { t } from './copy.js';

  let { q = $bindable(''), hits, fit, goLane, center } = $props();
  const R = $derived(dlg.R), lane = $derived(R.own[dlg.cur]);
  let listOpen = $state(false);
  function go(id){ select(id); center(id); }
  function key(e){
    if (e.key === 'Escape'){ q = ''; listOpen = false; e.stopPropagation(); return; }
    if (e.key !== 'Enter' || !hits.length) return;
    const i = hits.findIndex(h => h.n === dlg.cur); go(hits[(i + 1) % hits.length].n);
  }
  function add(){ const name = addNode(dlg.doc); select(name); center(name); }
</script>

<div class="rhd">
  <h3>{t('routeT')}</h3>
  <span class="rcap">LINE {pad2(lane + 1)} / {pad2(R.bands.length)} · <b>{laneName(R, R.bands[lane])}</b></span>
  <div class="seq">
    {#each R.bands as b, i}
      <button class="sq" class:on={i === lane} class:past={i < lane} type="button" title="{pad2(i + 1)} · {laneName(R, b)}" aria-label="{pad2(i + 1)} {laneName(R, b)}" onclick={() => goLane(i)}><i class="xs"></i></button>
    {/each}
  </div>
  <span class="rsp"></span>
  <label class="find">
    <svg viewBox="0 0 16 16" aria-hidden="true"><circle cx="7" cy="7" r="4.6"/><path d="M10.4 10.4 14 14"/></svg>
    <input type="search" bind:value={q} onkeydown={key} onfocus={() => { listOpen = true; }} onblur={() => setTimeout(() => { listOpen = false; }, 150)} placeholder={t('find')} autocomplete="off" spellcheck="false" />
    {#if q.trim()}<span class="qn">{t('hits', hits.length)}</span>{/if}
    {#if listOpen && q.trim()}
      <div class="hitlist">{#each hits.slice(0, 40) as h (h.n)}<button type="button" onmousedown={() => go(h.n)}><b>&lt;{h.n}&gt;</b>{h.s.slice(0, 48)}</button>{:else}<span>{t('hits', 0)}</span>{/each}</div>
    {/if}
  </label>
  <button class="lk2" type="button" title={t('newNodeT')} onclick={add}>{t('newNode')}</button>
  <button class="lk2" type="button" onclick={fit}>{t('fit')}</button>
  <button class="lk2" type="button" aria-pressed={dlg.map} onclick={() => { dlg.map = !dlg.map; }}>{t(dlg.map ? 'collapse' : 'expand')}<kbd>M</kbd></button>
</div>

<style>
  .rhd{position:relative;display:flex;align-items:center;gap:14px;padding:0 30px 0 12px;white-space:nowrap;min-width:0}
  .rhd::after{content:"";position:absolute;left:12px;right:30px;bottom:0;border-top:1px dashed rgba(233,238,250,.24)}
  :global(.mapmode) .rhd{padding-left:30px}
  :global(.mapmode) .rhd::after{left:30px}
  .rhd h3{margin:0;font:600 17px/1 var(--f-zhs);letter-spacing:.42em;flex:none}
  .rcap{font:500 8.5px/1 var(--f-mono);letter-spacing:.2em;color:var(--fg3);min-width:0;overflow:hidden;text-overflow:ellipsis}
  .rcap b{font:600 11px/1 var(--f-zh);letter-spacing:.06em;color:var(--fg)}
  .seq{position:relative;flex:none;display:flex;align-items:center;gap:3px;height:26px}
  .sq{position:relative;width:16px;height:16px;color:#5d6478;transition:color .25s}
  .sq .xs{position:absolute;inset:3px;transition:transform .25s var(--ease)}
  .sq.past{color:var(--peri)}
  .sq.on{color:#9db4ff}
  .sq.on .xs{transform:scale(1.35);--xw:1.1px}
  .sq:hover:not(.on){color:var(--fg)}
  .rsp{flex:1}
  .find{position:relative;display:flex;align-items:center;gap:7px;height:30px;width:200px;flex:0 1 200px;min-width:120px;border-bottom:1px solid var(--line3);color:var(--fg3);transition:border-color .2s}
  .find:focus-within{border-color:var(--acc)}
  .find svg{width:14px;height:14px;flex:none;fill:none;stroke:currentColor;stroke-width:1.5}
  .find input{flex:1;min-width:0;background:none;border:0;outline:0;color:var(--fg);font:12.5px/1 var(--f-ui)}
  .find input::placeholder{color:var(--fg3)}
  .qn{font:600 9.5px/1 var(--f-mono);color:var(--warn);white-space:nowrap}
  .hitlist{position:absolute;z-index:6;left:0;right:-40px;top:calc(100% + 4px);max-height:300px;overflow-y:auto;display:grid;background:var(--plate);box-shadow:0 0 0 1px var(--line2),0 16px 34px rgba(0,0,0,.35)}
  .hitlist button,.hitlist span{display:block;padding:7px 10px;text-align:left;font:12px/1.4 var(--f-zh);color:var(--ink-fg2);white-space:nowrap;overflow:hidden;text-overflow:ellipsis}
  .hitlist button:hover{background:var(--ink2)}
  .hitlist b{margin-right:8px;font:700 11px/1 var(--f-mono);color:var(--acc)}
  .lk2{display:inline-flex;align-items:center;gap:7px;height:30px;padding:0 2px;font:600 12px/1 var(--f-zh);color:var(--fg2);border-bottom:1px solid var(--line3)}
  .lk2:hover,.lk2[aria-pressed="true"]{color:var(--acc-hi);border-color:var(--acc)}
  .lk2 kbd{font:600 9px/1 var(--f-mono);color:var(--fg3)}
  @media (max-width:1560px){.find{width:150px}}
  @media (max-width:1320px){.rcap{display:none}}
  @media (max-width:860px){.rhd{padding:0 12px;gap:10px;flex-wrap:wrap}.rhd::after{left:12px;right:12px}}
</style>
