<script>
  import { dlg, select, toggleSheet, sheetOn } from '../lib/dialogue.svelte.js';
  import { entryTag, laneName } from '../lib/route.js';
  import { countTrigsOn } from '../lib/dlgedit.js';
  import { pad2 } from '../lib/pages.js';
  import { t } from './copy.js';

  const doc = $derived(dlg.doc), R = $derived(dlg.R);
  const idx = $derived(doc.order.indexOf(dlg.cur)), bi = $derived(R.own[dlg.cur]);
  const ents = $derived(R.entry.filter(e => e.node === dlg.cur));
  const mine = $derived(countTrigsOn(doc, dlg.cur));
  const openTrig = e => { dlg.sheet = {kind:'trig', i:e.ti}; };
</script>

<div class="st-title">
  <div class="tt-l">
    <div class="tt-tags"><span class="tag">NODE {pad2(idx + 1)} / {doc.order.length}</span>
      {#each ents as e}<button class="tag acc" type="button" title={t(e.tr ? 'trigOpen' : 'headOpen')} onclick={() => e.tr ? openTrig(e) : toggleSheet('head')}>{entryTag(e)}</button>{/each}
      <span class="tag-sub">ROUTE {pad2(bi + 1)}</span></div>
    <div class="tt-main">
      {#key dlg.cur}<h2 class="tt-id" style:--len={dlg.cur.length}>{dlg.cur}</h2>{/key}
      <div class="tt-sub"><i class="dash"></i><span>{laneName(R, R.bands[bi])}</span><i class="xs"></i></div>
    </div>
  </div>
  <div class="tt-r">
    <button class="pg-a" type="button" aria-label={t('pgPrev')} disabled={idx <= 0} onclick={() => select(doc.order[idx - 1])}><svg viewBox="0 0 24 12" aria-hidden="true"><path d="M23 6H2M7 1L2 6l5 5"/></svg></button>
    <span class="pg-num">{pad2(idx + 1)}</span><i class="pg-line"></i><span class="pg-tot">{doc.order.length}</span>
    <button class="pg-a" type="button" aria-label={t('pgNext')} disabled={idx >= doc.order.length - 1} onclick={() => select(doc.order[idx + 1])}><svg viewBox="0 0 24 12" aria-hidden="true"><path d="M1 6h21M17 1l5 5-5 5"/></svg></button>
    <button class="kb2" type="button" title={t('headD')} data-sheet="head:-1" aria-expanded={sheetOn('head')} onclick={() => toggleSheet('head')}>
      <svg viewBox="0 0 16 16" aria-hidden="true"><path d="M3.5 1.5h6l3 3v10h-9zM9.5 1.5v3h3M5.5 8h5M5.5 10.5h5M5.5 13h3"/></svg><span><em>{t('headBtn')}</em><small>SCRIPT</small></span></button>
    <button class="kb2" class:has={mine} type="button" title={t('trigD')} data-sheet="trig:-1" aria-expanded={sheetOn('trig')} onclick={() => toggleSheet('trig')}>
      <svg viewBox="0 0 16 16" aria-hidden="true"><circle cx="8" cy="8" r="5"/><path d="M8 1v4M8 11v4M1 8h4M11 8h4"/></svg><span><em>{t('trigBtn')}</em><small>TRIGGERS</small></span>
      <b>{mine ? mine + ' / ' + doc.triggers.length : doc.triggers.length}</b></button>
  </div>
</div>

<style>
  .st-title{position:relative;z-index:3;display:flex;align-items:flex-end;justify-content:space-between;gap:24px;padding:20px 22px 2px 52px;min-width:0}
  .tt-l{position:relative;min-width:0}
  .tt-tags{display:flex;flex-wrap:wrap;align-items:center;gap:6px;margin-bottom:10px}
  button.tag{border:0;cursor:pointer}
  button.tag:hover{filter:brightness(1.12)}
  .tt-main{position:relative;display:flex;align-items:flex-end;gap:18px;min-width:0}
  .tt-id{position:relative;flex:none;margin:0;padding-bottom:9px;font:600 56px/.95 var(--f-serif);letter-spacing:-.01em;white-space:nowrap;
    font-size:max(30px,min(58px,calc(max(180px,40cqw) / (var(--len) * .6))));
    background:var(--grad);-webkit-background-clip:text;background-clip:text;color:transparent}
  .tt-id::after{content:"";position:absolute;left:2px;bottom:0;width:min(100%,56px);height:3px;background:var(--acc)}
  :global(.motion) .tt-id{animation:idIn .55s var(--ease) backwards}
  @keyframes idIn{from{opacity:0;transform:translateY(12px)}}
  .tt-sub{display:flex;align-items:center;gap:12px;padding-bottom:10px;font:500 15px/1.2 var(--f-zhs);letter-spacing:.42em;color:var(--fg);min-width:0}
  .tt-sub span{white-space:nowrap;overflow:hidden;text-overflow:ellipsis}
  .tt-sub .dash{flex:none;width:30px;height:1px;background:var(--fg)}
  .tt-sub .xs{flex:none;width:9px;height:9px;color:var(--acc);--xw:.9px}
  .tt-r{flex:none;display:flex;align-items:center;gap:10px;padding-bottom:12px}
  .pg-a{width:32px;height:30px;display:grid;place-items:center;color:var(--fg2)}
  .pg-a:hover:not(:disabled){color:var(--acc-hi)}
  .pg-a svg{width:22px;height:12px;fill:none;stroke:currentColor;stroke-width:1.4}
  .pg-num{font:400 26px/1 var(--f-serif);color:var(--fg)}
  .pg-line{flex:none;width:1px;height:24px;background:var(--line3);transform:rotate(24deg)}
  .pg-tot{font:500 11px/1 var(--f-mono);color:var(--fg3)}
  .kb2{display:flex;align-items:center;gap:9px;height:38px;margin-left:6px;padding:0 10px 0 12px;background:var(--plate);box-shadow:0 0 0 1px var(--line2);font:600 12.5px/1 var(--f-zh);color:var(--fg);transition:box-shadow .2s,color .2s}
  .kb2 svg{width:15px;height:15px;fill:none;stroke:currentColor;stroke-width:1.5}
  .kb2>span{display:grid;gap:4px}
  .kb2 em{font-style:normal}
  .kb2 small{font:600 6.5px/1 var(--f-mono);letter-spacing:.22em;color:var(--fg3)}
  .kb2 b{min-width:18px;height:18px;display:grid;place-items:center;padding:0 5px;background:var(--tag);color:var(--tag-ink);font:700 10px/1 var(--f-mono)}
  .kb2.has b{background:var(--acc-fill);color:var(--acc-ink)}
  .kb2:hover,.kb2[aria-expanded="true"]{color:var(--acc-hi);box-shadow:0 0 0 1px var(--acc)}
  @container stz (max-width:980px){.kb2>span{display:none}.kb2{padding:0 9px}}
  @media (max-width:860px){.st-title{padding:16px 12px 4px;flex-wrap:wrap}}
</style>
