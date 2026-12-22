<script>
  import { untrack } from 'svelte';
  import { tour, shell, toast } from './lib/shell.svelte.js';
  import { dlg, select, beatsOf } from './lib/dialogue.svelte.js';
  import { hasNode } from './lib/trig.js';
  import { prefGet, prefSet } from './lib/prefs.svelte.js';
  import { pad2 } from './lib/pages.js';
  import { tt } from './lib/i18n.js';
  import { t } from './dialogue/copy.js';
  import TC from './tourcopy.js';

  const tp = tt(TC), sel = s => () => document.querySelector(s);
  const DLG = [
    {k:'open', el:sel('[data-tour="open"]')},
    {k:'stage', el:sel('.plate')},
    {k:'opts', el:sel('.st-box .bx-opts'), prep:showOpts},
    {k:'route', el:sel('.route')},
    {k:'iss', el:() => document.querySelector('.bot .iss') || document.querySelector('.bot .bst')},
    {k:'save', el:sel('.btn-pri')}
  ].map(s => ({...s, t:() => t('tg_' + s.k), d:() => t('tg_' + s.k + '_d')}));
  const PAGE = {quest:'q_pane q_new q_obj q_stat q_save', chapter:'c_new c_sub c_obj c_auto c_save', cloth:'b_who b_grp b_def b_bad b_save',
    assort:'a_who a_wall a_add a_par a_save', back:'k_what k_secs k_do', about:'i_spec i_steps i_mods i_env', help:'h_lead h_card h_again'};
  const stopsOf = p => p === 'dlg' ? DLG : PAGE[p].split(' ').map(k => ({k, el:sel(k.endsWith('_save') ? '.btn-pri' : `[data-tour="${k}"]`),
    t:() => tp('tr_' + k), d:() => tp('tr_' + k + '_d')}));
  let at = $state(-1), lay = $state(), card = $state(), G = $state(null), side = $state(''), swing = $state(0), S = $state.raw([]);
  let auto = false, back = null, kind = '';
  function showOpts(){
    const has = id => dlg.doc.nodes[id].opts.length, id = has(dlg.cur) ? dlg.cur : dlg.doc.order.find(has); if (!id) return;
    const line = beatsOf(dlg.doc.nodes[id]).findIndex(b => b.k === 'npc');
    if (id !== dlg.cur) select(id, line); else dlg.beat = line;
  }
  function start(p, isAuto){
    if (at >= 0 || p === 'dlg' && !dlg.doc) return;
    const s = p === 'dlg' ? DLG : stopsOf(p).filter(x => x.el());
    if (!s.length) return false;
    if (p === 'dlg'){ dlg.sheet = null; dlg.map = false; dlg.picking = false; }
    shell.page = p; prefSet('next.tour.' + p, '1');
    S = s; kind = p; auto = isAuto; back = p === 'dlg' ? {cur:dlg.cur, beat:dlg.beat} : null;
    go(0);
    return true;
  }
  function go(i){ if (i < 0 || i >= S.length) return; at = i; S[i].prep?.(); queueMicrotask(place); }
  function end(){
    if (at < 0) return;
    at = -1;
    if (kind === 'dlg' && back && dlg.doc && hasNode(dlg.doc, back.cur) && (back.cur !== dlg.cur || back.beat !== dlg.beat)) select(back.cur, back.beat);
    if (auto) toast(t('tourAgain'));
  }
  $effect(() => {
    if (!tour.want || tour.want === 'dlg' && !dlg.doc) return;
    const p = tour.want; tour.want = null;
    untrack(() => { ['dlg', ...Object.keys(PAGE)].forEach(k => prefSet('next.tour.' + k, '')); start(p, false); });
  });
  $effect(() => {
    const p = shell.page, ready = p === 'dlg' ? !!dlg.doc : !!PAGE[p];
    if (!ready || window.__QUIET || prefGet('next.tour.' + p)) return;
    let n = 0; const T = setInterval(() => { if (shell.page !== p || untrack(() => start(p, true)) !== false || ++n > 8) clearInterval(T); }, 600);
    return () => clearInterval(T);
  });

  function place(){
    if (at < 0 || !lay || !card) return;
    const el = S[at].el(); el?.scrollIntoView({block:'nearest', inline:'nearest'});
    const W = lay.clientWidth, H = lay.clientHeight, o = lay.getBoundingClientRect(), r = el && el.getBoundingClientRect();
    const h = r && r.width && r.height ? {l:Math.max(5, r.left - o.left - 8), t:Math.max(5, r.top - o.top - 8), r:Math.min(W - 5, r.right - o.left + 8), b:Math.min(H - 5, r.bottom - o.top + 8)} : null;
    const cw = card.offsetWidth, ch = card.offsetHeight, g = 34, m = 12, cl = (v, a, b) => Math.max(a, Math.min(b, v)), fx = v => cl(v, m, W - cw - m), fy = v => cl(v, m, H - ch - m);
    let s = '', x = (W - cw) / 2, y = fy(H * .4 - ch / 2), E = null, A = null;
    if (h){
      const cx = (h.l + h.r) / 2, cy = (h.t + h.b) / 2;
      if (H - h.b - g - m >= ch){ s = 'b'; x = fx(cx - cw / 2); y = h.b + g; }
      else if (h.t - g - m >= ch){ s = 't'; x = fx(cx - cw / 2); y = h.t - g - ch; }
      else if (W - h.r - g - m >= cw){ s = 'r'; x = h.r + g; y = fy(cy - ch / 2); }
      else if (h.l - g - m >= cw){ s = 'l'; x = h.l - g - cw; y = fy(cy - ch / 2); }
      else { x = fx(h.l + 16); y = fy(h.b - ch - 16); }
    }
    const st = h && {x:Math.max(4, h.l - 5), y:Math.max(4, h.t - 5)}; if (st){ st.w = Math.min(W - 4, h.r + 5) - st.x; st.h = Math.min(H - 4, h.b + 5) - st.y; }
    if (h && s){
      const cx = (h.l + h.r) / 2, cy = (h.t + h.b) / 2;
      E = s === 'b' ? [cl(cx, x + 26, x + cw - 26), y - 4] : s === 't' ? [cl(cx, x + 26, x + cw - 26), y + ch + 4] : s === 'r' ? [x - 4, cl(cy, y + 26, y + ch - 26)] : [x + cw + 4, cl(cy, y + 26, y + ch - 26)];
      A = s === 'b' || s === 't' ? [cl(E[0], st.x + 14, st.x + st.w - 14), s === 'b' ? st.y + st.h : st.y] : [s === 'r' ? st.x + st.w : st.x, cl(E[1], st.y + 14, st.y + st.h - 14)];
    }
    G = {h, st, x, y, E, A}; side = s; swing++;
    queueMicrotask(() => card?.querySelector('.tg-nx')?.focus({preventScroll:true}));
  }
  function keys(e){
    if (at < 0) return;
    const k = e.key;
    if (k === 'Escape'){ e.preventDefault(); end(); }
    else if (k === 'ArrowRight'){ e.preventDefault(); at < S.length - 1 ? go(at + 1) : end(); }
    else if (k === 'ArrowLeft'){ e.preventDefault(); go(at - 1); }
    else if (k === 'Tab'){ const bs = [...card.querySelectorAll('button')], i = bs.indexOf(document.activeElement); e.preventDefault(); bs[i < 0 ? 0 : (i + (e.shiftKey ? bs.length - 1 : 1)) % bs.length]?.focus(); }
    else return;
    e.stopPropagation();
  }
  const xm = (a, b) => `M${a - 4} ${b - 4}l8 8m0-8-8 8`;
</script>

<svelte:window onkeydowncapture={keys} onresize={place} />
{#if at >= 0}
  <div class="tour" bind:this={lay}>
    <div class="tg-hole" style={G?.h ? `left:${G.h.l}px;top:${G.h.t}px;width:${G.h.r - G.h.l}px;height:${G.h.b - G.h.t}px` : ''}></div>
    <svg class="tg-art" aria-hidden="true">
      {#if G?.st}
        <rect class="tg-st" x={G.st.x} y={G.st.y} width={G.st.w} height={G.st.h} />
        {#each [[G.st.x, G.st.y], [G.st.x + G.st.w, G.st.y], [G.st.x, G.st.y + G.st.h], [G.st.x + G.st.w, G.st.y + G.st.h]] as [a, b]}<path class="tg-x" d={xm(a, b)} />{/each}
        {#if G.E}<path class="tg-ch" d="M{G.A[0]} {G.A[1]}L{G.E[0]} {G.E[1]}" /><circle class="tg-rg" cx={G.A[0]} cy={G.A[1]} r="3.6" /><circle class="tg-rg" cx={G.E[0]} cy={G.E[1]} r="3.6" />{/if}
      {/if}
    </svg>
    {#key swing}
      <div class="tg-card" bind:this={card} data-side={side} role="dialog" aria-modal="true" aria-labelledby="tgT" aria-describedby="tgP"
        style:left="{G?.x ?? 0}px" style:top="{G?.y ?? 0}px" style:--ox={G?.E ? (G.E[0] - G.x).toFixed(0) + 'px' : '50%'} style:--oy={G?.E ? (G.E[1] - G.y).toFixed(0) + 'px' : '0'}>
        <div class="tg-hd"><span class="tg-k"><b>GUIDE</b><small>{t('tourK')}</small></span><span class="tg-no"><b>{pad2(at + 1)}</b><small>/ {pad2(S.length)}</small></span></div>
        <b class="tg-t" id="tgT">{S[at].t()}</b><p class="tg-p" id="tgP">{S[at].d()}</p>
        <div class="tg-ft">
          <span class="tg-dots" aria-hidden="true">{#each S as _, j}<i class:done={j < at} class:on={j === at}></i>{/each}</span>
          {#if at < S.length - 1}<button class="tg-sk" type="button" onclick={end}>{t('tourSkip')}</button>{/if}
          {#if at}<button class="tg-pv" type="button" title={t('tourPrev')} aria-label={t('tourPrev')} onclick={() => go(at - 1)}><svg viewBox="0 0 24 12" aria-hidden="true"><path d="M23 6H2M7 1L2 6l5 5"/></svg></button>{/if}
          <button class="tg-nx" type="button" onclick={() => at < S.length - 1 ? go(at + 1) : end()}>{t(at < S.length - 1 ? 'tourNext' : 'tourDone')}{#if at < S.length - 1}<svg viewBox="0 0 24 12" aria-hidden="true"><path d="M1 6h21M17 1l5 5-5 5"/></svg>{/if}</button>
        </div>
      </div>
    {/key}
  </div>
{/if}

<style>
  .tour{position:absolute;inset:0;z-index:45;overflow:hidden}
  :global(.motion) .tour{animation:tgFade .35s ease both}
  @keyframes tgFade{from{opacity:0}}
  .tg-hole{position:absolute;left:50%;top:50%;width:0;height:0;pointer-events:none;box-shadow:0 0 0 300vmax var(--veil)}
  :global(.motion) .tg-hole{transition:left .42s var(--ease),top .42s var(--ease),width .42s var(--ease),height .42s var(--ease)}
  .tg-art{position:absolute;left:0;top:0;z-index:1;width:100%;height:100%;overflow:visible;pointer-events:none}
  .tg-st{fill:none;stroke:#fff;stroke-opacity:.9;stroke-width:1.5;stroke-dasharray:7 5}
  :global(.motion) .tg-st{animation:tgRun 2.4s linear infinite}
  @keyframes tgRun{to{stroke-dashoffset:-24}}
  .tg-x{fill:none;stroke:#fff;stroke-width:2.2}
  .tg-ch{fill:none;stroke:#dde3f0;stroke-width:3.4;stroke-linecap:round;stroke-dasharray:0 5.4}
  .tg-rg{fill:none;stroke:#dde3f0;stroke-width:1.7}
  .tg-card{position:absolute;z-index:2;width:min(344px,calc(100% - 24px));padding:15px 18px 14px;background:var(--plate);color:var(--fg);
    outline:1px dashed var(--line3);outline-offset:-6px;box-shadow:0 0 0 1px var(--line2),0 26px 60px rgba(8,12,28,.36);transform-origin:var(--ox,50%) var(--oy,0)}
  :global(.motion) .tg-card{animation:tgIn .95s cubic-bezier(.3,.7,.4,1) both}
  @keyframes tgIn{0%{opacity:0;transform:translateY(-8px) rotate(-4deg)}28%{opacity:1;transform:rotate(2.8deg)}52%{transform:rotate(-1.4deg)}76%{transform:rotate(.55deg)}100%{transform:none}}
  .tg-hd{display:flex;align-items:flex-end;gap:10px;margin-bottom:12px;padding:2px 0 10px;border-bottom:1px solid var(--line2)}
  .tg-k{display:flex;flex-direction:column;gap:6px}
  .tg-k b{display:flex;align-items:center;gap:6px;font:700 8.5px/1 var(--f-mono);letter-spacing:.24em}
  .tg-k b::before{content:"";width:7px;height:7px;background:var(--acc)}
  .tg-k small{font:500 8.5px/1 var(--f-mono);letter-spacing:.22em;color:var(--fg3)}
  .tg-no{margin-left:auto;display:flex;align-items:baseline;gap:6px;white-space:nowrap}
  .tg-no b{font:400 40px/.76 var(--f-serif);background:var(--grad);-webkit-background-clip:text;background-clip:text;color:transparent}
  .tg-no small{font:600 9px/1 var(--f-mono);letter-spacing:.2em;color:var(--fg3)}
  .tg-t{display:block;margin:0 0 7px;font:600 18px/1.35 var(--f-zhs);letter-spacing:.32em;color:var(--fg)}
  :global(:root:lang(en)) .tg-t{font:italic 400 24px/1.15 var(--f-serif);letter-spacing:.01em}
  .tg-p{margin:0;font:13px/1.75 var(--f-zh);color:var(--fg2)}
  :global(:root:lang(en)) .tg-p{font-family:var(--f-ui);line-height:1.6}
  .tg-ft{display:flex;align-items:center;gap:4px;margin-top:15px}
  .tg-dots{display:flex;align-items:center;gap:7px;margin-right:auto}
  .tg-dots i{width:8px;height:8px;color:var(--line3);
    background:linear-gradient(45deg,transparent 40%,currentColor 40% 60%,transparent 60%),linear-gradient(-45deg,transparent 40%,currentColor 40% 60%,transparent 60%)}
  .tg-dots i.done{color:var(--fg3)}
  .tg-dots i.on{color:var(--acc);transform:scale(1.4)}
  .tg-sk{height:30px;padding:0 10px;font:600 12px/1 var(--f-zh);letter-spacing:.14em;color:var(--fg3);transition:color .2s}
  .tg-sk:hover{color:var(--fg)}
  .tg-pv{width:30px;height:30px;display:grid;place-items:center;color:var(--fg2);box-shadow:inset 0 0 0 1px var(--line3);transition:color .2s,box-shadow .2s}
  .tg-pv:hover{color:var(--acc-hi);box-shadow:inset 0 0 0 1px var(--acc)}
  .tg-nx{display:flex;align-items:center;gap:10px;height:30px;margin-left:4px;padding:0 12px 0 14px;background:var(--tag);color:var(--tag-ink);
    font:700 12.5px/1 var(--f-zh);letter-spacing:.14em;white-space:nowrap;transition:filter .2s}
  .tg-nx:hover{filter:brightness(1.15)}
  .tg-pv svg,.tg-nx svg{width:18px;height:9px;fill:none;stroke:currentColor;stroke-width:1.4}
</style>
