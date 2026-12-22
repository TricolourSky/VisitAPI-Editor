<script>
  import { t, tOther } from './lib/i18n.js';
  import { ui } from './lib/prefs.svelte.js';
  import { acts, shell, toast } from './lib/shell.svelte.js';
  import { build } from './lib/build.svelte.js';
  import { PAGES, secNo } from './lib/pages.js';
  import Plate from './shared/pack/Plate.svelte';

  let mods, saving = $state(false), busy = false;
  const tabs = [...PAGES, 'set'].map(p => [p, secNo(p)]);
  const a = $derived(acts[shell.page] || {});
  const WIN = !!window.chrome?.webview;
  let maxed = $state(false);
  const wc = cmd => window.chrome.webview.postMessage({cmd});
  const rz = (e, edge) => { if (e.button !== 0) return; e.preventDefault(); window.chrome.webview.postMessage({cmd:'resize', edge}); };
  $effect(() => {
    if (!WIN) return;
    const h = e => { if (e.data && typeof e.data === 'object' && 'maximized' in e.data) maxed = !!e.data.maximized; };
    window.chrome.webview.addEventListener('message', h);
    return () => window.chrome.webview.removeEventListener('message', h);
  });
  function fitMods(){
    const over = () => mods.scrollWidth > mods.clientWidth + 1;
    mods.classList.remove('nobox', 'compact');
    if (over()) mods.classList.add('nobox');
    if (over()){ mods.classList.remove('nobox'); mods.classList.add('compact'); }
  }
  $effect(() => { ui.lang; shell.page; fitMods(); });
  $effect(() => { const ro = new ResizeObserver(fitMods); ro.observe(mods); return () => ro.disconnect(); });
  /* busy 只挡「上一次的存盘请求还在路上」（防连点），挡下当场说一声。编译在跑时照常存：各页的 save 写完盘就回来、编译交给 buildNow
     （编译中又存一次：跑完补编一次，lib/build.svelte.js）—— 别让 save 等编译，不然没编完时点保存什么都不做也不说。
     填充和「写入中」写完再留一会儿，不挡下一次 */
  /* 按钮上的字：写盘时「写入中」；编译在跑或有补编在排队时「编译中」（任务页、章节页没有底栏的编译小牌，靠它看出还在编），只是说一声、不挡点击 */
  const label = $derived(saving ? 'saving' : build.running ? 'building' : 'save');
  async function save(){
    if (busy){ toast(t('save_busy'), ''); return; }
    busy = saving = true;
    try { await a.save(); } finally { busy = false; setTimeout(() => { if (!busy) saving = false; }, ui.motion ? 700 : 0); }
  }
</script>

{#snippet icon(d)}<svg viewBox="0 0 16 16" aria-hidden="true"><path {d}/></svg>{/snippet}

<header class="top" class:win={WIN}>
  {#if WIN && !maxed}
    <!-- svelte-ignore a11y_no_static_element_interactions -->
    <div class="rz" data-rz="tl" onpointerdown={e => rz(e, 'tl')}></div>
    <!-- svelte-ignore a11y_no_static_element_interactions -->
    <div class="rz" data-rz="top" onpointerdown={e => rz(e, 'top')}></div>
    <!-- svelte-ignore a11y_no_static_element_interactions -->
    <div class="rz" data-rz="tr" onpointerdown={e => rz(e, 'tr')}></div>
  {/if}
  <div class="brand">
    <svg viewBox="0 0 40 40" aria-hidden="true"><path d="M8 11.5 20 3l12 8.5V37H8z" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linejoin="round"/><circle cx="20" cy="10.5" r="2.6" fill="none" stroke="currentColor" stroke-width="1.6"/><path class="v" d="M13.2 17.5 20 31l6.8-13.5" fill="none" stroke="currentColor" stroke-width="2.6"/></svg>
    <div><b>VISITAPI</b><small>EDITOR · NARRATIVE TOOLKIT</small></div>
  </div>
  <nav class="mods" bind:this={mods} aria-label="Modules">
    {#each tabs as [p, no]}
      <button class="mt" class:on={p === shell.page} type="button" title={t('nav_' + p)} aria-current={p === shell.page ? 'page' : undefined} onclick={() => { shell.page = p; }}>
        <i>{no}</i><span class="mt-l"><b>{t('nav_' + p)}</b><small class:zh={ui.lang === 'en'}>{tOther('nav_' + p)}</small></span>
      </button>
    {/each}
  </nav>
  <div class="tools">
    {#if a.plate}<Plate kind={a.plate} />{/if}
    {#if a.badge?.()}{@const bd = a.badge()}<span class="trader"><b>{bd.b}</b><i>{bd.i}</i></span>{/if}
    {#each a.tools?.() || [] as x}
      <button class={x.label ? 'btn-sec' : 'ib'} type="button" title={x.title} aria-expanded={x.on ?? undefined} data-tour={x.tour} onclick={x.run}>{@render icon(x.icon)}{#if x.label}<span>{x.label}</span>{/if}</button>
    {/each}
    {#if a.save}
      <button class="btn-pri" class:dirty={a.dirty?.()} class:saving type="button" onclick={save}>
        <span class="pri-fill"></span><i class="sdot"></i><span class="pri-t">{t(label)}</span><small>SAVE · CTRL S</small>
        <svg viewBox="0 0 24 12" aria-hidden="true"><path d="M1 6h21M17 1l5 5-5 5"/></svg></button>
    {/if}
    {#if WIN}
      <div class="wcap" role="group" aria-label={t('win_ctl')}>
        <button type="button" data-wc="min" title={t('win_min')} aria-label={t('win_min')} onclick={() => wc('min')}><svg viewBox="0 0 12 12" aria-hidden="true"><path d="M1 6.5h10"/></svg></button>
        <button type="button" data-wc="max" title={t(maxed ? 'win_restore' : 'win_max')} aria-label={t(maxed ? 'win_restore' : 'win_max')} onclick={() => wc('max')}>
          {#if maxed}<svg viewBox="0 0 12 12" aria-hidden="true"><path d="M3.5 3.5V1.5h7v7h-2M1.5 3.5h7v7h-7z"/></svg>
          {:else}<svg viewBox="0 0 12 12" aria-hidden="true"><path d="M1.5 1.5h9v9h-9z"/></svg>{/if}</button>
        <button class="x" type="button" data-wc="close" title={t('win_close')} aria-label={t('win_close')} onclick={() => wc('close')}><svg viewBox="0 0 12 12" aria-hidden="true"><path d="M2 2l8 8M10 2l-8 8"/></svg></button>
      </div>
    {/if}
  </div>
</header>

<style>
  .top{position:relative;display:flex;align-items:center;gap:16px;padding:0 30px;min-width:0;user-select:none}
  .top::after{content:"";position:absolute;left:30px;right:30px;bottom:0;height:1px;background:var(--line2)}
  .top::before{content:"";position:absolute;left:30px;right:30px;bottom:1px;height:6px;pointer-events:none;opacity:.7;
    background:repeating-linear-gradient(90deg,var(--line3) 0 1px,transparent 1px 12px) left bottom/100% 3px no-repeat,repeating-linear-gradient(90deg,var(--line3) 0 1px,transparent 1px 120px) left bottom/100% 6px no-repeat}
  .brand{display:flex;align-items:center;gap:12px;white-space:nowrap}
  .brand svg{width:34px;height:34px;color:var(--fg);flex:none}
  .brand svg .v{stroke:var(--acc)}
  .brand b{display:block;font:800 14px/1 var(--f-ui);letter-spacing:.26em}
  .brand small{display:block;margin-top:6px;font:500 7.5px/1 var(--f-mono);letter-spacing:.3em;color:var(--fg3)}
  .mods{flex:1;align-self:stretch;display:flex;justify-content:safe center;min-width:0;overflow-x:auto}
  .mods::-webkit-scrollbar{height:0}
  .mt{position:relative;flex:none;display:flex;align-items:center;gap:6px;padding:0 10px;font:500 13px/1 var(--f-zhs);letter-spacing:.12em;color:var(--fg3);white-space:nowrap;transition:color .2s}
  .mt+.mt::before{content:"";position:absolute;left:0;top:50%;width:1px;height:16px;margin-top:-8px;background:var(--line2)}
  .mt i{display:grid;place-items:center;min-width:18px;height:16px;padding:0 3px;box-shadow:inset 0 0 0 1px var(--line3);font:600 8.5px/1 var(--f-mono);font-style:normal;letter-spacing:.04em;transition:background .2s,color .2s,box-shadow .2s}
  .mt-l{display:flex;flex-direction:column;gap:5px}
  .mt-l b{font-weight:500;line-height:1}
  .mt-l small{font:600 6.5px/1 var(--f-mono);letter-spacing:.2em;color:var(--fg3);opacity:.75;transition:color .2s,opacity .2s}
  .mt-l small.zh{font:500 8.5px/1 var(--f-zh);letter-spacing:.3em}
  .mt:hover{color:var(--fg)}
  .mt:hover i{box-shadow:inset 0 0 0 1px var(--fg3)}
  .mt.on{color:var(--fg)}
  .mt.on::after{content:"";position:absolute;z-index:1;left:9px;right:9px;bottom:0;height:3px;background:var(--acc)}
  .mt.on i{background:var(--acc-fill);color:var(--acc-ink);box-shadow:none}
  .mt.on .mt-l small{color:var(--acc-hi);opacity:1}
  .mods:global(.nobox) .mt i{display:none}
  .mods:global(.nobox) .mt{padding:0 8px;letter-spacing:.06em}
  .mods:global(.compact) .mt:not(.on) .mt-l{display:none}
  .mods:global(.compact) .mt{padding:0 6px}
  .tools{display:flex;align-items:center;gap:14px}
  .trader{display:flex;align-items:center;gap:8px;height:22px;padding:0 8px;background:var(--nametag);box-shadow:inset 0 0 0 1px var(--navy);white-space:nowrap}
  .trader b{font:600 13px/1 var(--f-serif);letter-spacing:.18em;color:var(--navy)}
  .trader i{font:500 8.5px/1 var(--f-mono);font-style:normal;letter-spacing:.1em;color:var(--fg2)}
  .ib{width:30px;height:30px;display:grid;place-items:center;color:var(--fg2);transition:color .2s,background .2s}
  .ib:hover,.ib[aria-expanded="true"]{color:var(--fg);background:var(--ink2)}
  .ib svg{width:16px;height:16px;fill:none;stroke:currentColor;stroke-width:1.5}
  .btn-sec{display:flex;align-items:center;gap:8px;height:40px;padding:0 14px;box-shadow:inset 0 0 0 1px var(--line3);font:700 13px/1 var(--f-zh);letter-spacing:.12em;color:var(--fg);white-space:nowrap;transition:box-shadow .2s,color .2s}
  .btn-sec svg{width:15px;height:15px;fill:none;stroke:currentColor;stroke-width:1.4}
  .btn-sec:hover,.btn-sec[aria-expanded="true"]{color:var(--acc-hi);box-shadow:inset 0 0 0 1px var(--acc)}
  .btn-pri{position:relative;display:flex;align-items:center;gap:12px;height:40px;padding:0 16px 0 18px;overflow:hidden;background:var(--tag);color:var(--tag-ink);white-space:nowrap;transition:filter .2s}
  .btn-pri:hover{filter:brightness(1.15)}
  .pri-t{position:relative;font:700 14px/1 var(--f-zh);letter-spacing:.12em;min-width:3em}
  .btn-pri small{position:relative;font:600 8px/1 var(--f-mono);letter-spacing:.22em;opacity:.7}
  .btn-pri svg{position:relative;width:22px;height:12px;fill:none;stroke:currentColor;stroke-width:1.4}
  .sdot{position:relative;width:6px;height:6px;border-radius:50%;background:var(--acc);opacity:0;transition:opacity .2s}
  .btn-pri.dirty .sdot{opacity:1;animation:blink 1.1s steps(2) infinite}
  .pri-fill{position:absolute;inset:0;background:var(--acc-fill);transform:scaleX(0);transform-origin:left}
  .btn-pri.saving .pri-fill{animation:fill .75s var(--ease-io) forwards}
  @keyframes fill{to{transform:scaleX(1)}}
  .top.win{-webkit-app-region:drag;app-region:drag}
  .top.win button,.rz{-webkit-app-region:no-drag;app-region:no-drag}
  .rz{position:fixed;top:0;height:5px;z-index:1000}
  .rz[data-rz="top"]{left:10px;right:10px;cursor:ns-resize}
  .rz[data-rz="tl"]{left:0;width:10px;height:10px;cursor:nwse-resize}
  .rz[data-rz="tr"]{right:0;width:10px;height:10px;cursor:nesw-resize}
  .wcap{display:flex;margin-left:4px;padding-left:12px;border-left:1px solid var(--line2)}
  .wcap button{width:34px;height:30px;display:grid;place-items:center;color:var(--fg2);transition:background .15s,color .15s}
  .wcap button svg{width:12px;height:12px;fill:none;stroke:currentColor;stroke-width:1.2}
  .wcap button:hover{background:var(--ink2);color:var(--fg)}
  .wcap button.x:hover{background:var(--bad);color:#fff}
  @media (max-width:1700px){.btn-pri small,.btn-sec span{display:none}.tools{gap:10px}}
  @media (max-width:1320px){.top{gap:14px}.trader{display:none}}
  @media (max-width:860px){
    .top{flex-wrap:wrap;padding:10px 12px;gap:10px}
    .top::after{left:12px;right:12px}
    .tools{flex-wrap:wrap}
    .mods{order:3;flex-basis:100%;justify-content:flex-start}
    .mt{height:44px}
  }
</style>
