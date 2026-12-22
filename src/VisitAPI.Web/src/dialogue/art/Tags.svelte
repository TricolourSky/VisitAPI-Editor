<script>
  import { dlg, select, beatsOf } from '../../lib/dialogue.svelte.js';
  import { pad2 } from '../../lib/pages.js';
  import { t, issueMsg } from '../copy.js';

  let box = $state(), A = $state(), B = $state(), fig = $state(), num = $state(), xg = $state(), marks = $state(''), tick = $state(0);
  const doc = $derived(dlg.doc), n = $derived(doc.nodes[dlg.cur]), beats = $derived(beatsOf(n));
  const it = $derived(beats[Math.min(dlg.beat, beats.length - 1)]);
  const iss = $derived(dlg.iss.filter(x => x.go?.node === dlg.cur));
  const text = $derived(it.k === 'npc' ? n.npc : it.x.text || '');
  const cnt = $derived([...text.replace(/\s|\{[^}]*\}/g, '')].length), sec = $derived(Math.max(.5, cnt / (/[㐀-鿿]/.test(text) ? 5 : 15)));
  const no = $derived(pad2(doc.order.indexOf(dlg.cur) + 1));
  const line = $derived.by(() => { const all = doc.order.filter(id => dlg.R.own[id] === dlg.R.own[dlg.cur]), c = all.indexOf(dlg.cur), s = Math.max(0, Math.min(c - 5, all.length - 12)); return all.slice(s, s + 12); });

  function place(){
    const area = box?.parentElement, p = area?.querySelector('.plate'); if (!p || !p.offsetWidth) return;
    const W = area.clientWidth, H = area.clientHeight, pl = p.offsetLeft, pt = p.offsetTop, pr = pl + p.offsetWidth, pb = pt + p.offsetHeight;
    const showA = pt > 46, showB = H - pb > 44, hang = (x, y0, y1) => `<path d="M${x} ${y0}V${y1}"/><circle cx="${x}" cy="${y1}" r="3"/>`;
    A.style.cssText = `left:${pl + 40}px;top:${pt - 38}px;max-width:${(pr - pl) * .5}px;--sig:var(${iss.length ? '--warn' : '--ok'});visibility:${showA ? 'visible' : 'hidden'}`;
    B.style.cssText = `left:${pl + 40}px;top:${pb + 12}px;max-width:${(pr - pl) * .5}px;visibility:${showB ? 'visible' : 'hidden'}`;
    marks = (showA ? hang(pl + 51.5, pt - 25, pt) : '') + (showB ? hang(pl + 51.5, pb + 25, pb) : '');
    const fs = Math.round(Math.min(320, Math.max(120, pt * 1.7)));
    num.style.cssText = `right:${W - pr + 30}px;top:${pt - fs * .56}px;font-size:${fs}px;visibility:${pt > 70 ? 'visible' : 'hidden'}`;
    const room = pr - pl - 40 - B.offsetWidth - 24;
    fig.classList.remove('cut'); if (fig.offsetWidth > room) fig.classList.add('cut');
    fig.style.cssText = `right:${W - pr}px;top:${pb + 19}px;visibility:${showB && fig.offsetWidth <= room ? 'visible' : 'hidden'}`;
    xg.style.cssText = `left:${pr + Math.max(8, (W - pr - xg.offsetWidth) / 2)}px;top:${pt + 2}px;visibility:${W - pr > xg.offsetWidth + 12 ? 'visible' : 'hidden'}`;
  }
  $effect(() => { dlg.cur; dlg.beat; dlg.snap; dlg.tl; tick; place(); });
  $effect(() => { const ro = new ResizeObserver(() => { tick++; }); ro.observe(box.parentElement); return () => ro.disconnect(); });
</script>

<div class="st-ax" bind:this={box} aria-hidden="true">
  <svg class="marks">{@html marks}</svg>
  {#key dlg.cur}<b class="st-num" bind:this={num}>{no}</b>{/key}
  <p class="mn" bind:this={A}><b>{t(iss.length ? 'mnTodo' : 'mnOk')}</b>{iss.length ? t('mnIss', iss.length, issueMsg(iss[0].msg)) : t('mnClean')}</p>
  <p class="mn" bind:this={B}><b>{dlg.cur}</b>{t('mnCount', cnt, sec.toFixed(1), n.opts.length)}<i class="bars" style:width="{Math.min(16, Math.max(1, Math.round(sec))) * 4 - 2}px"></i></p>
  <p class="fig" bind:this={fig}><b>FIG. {no}</b><span>/ {pad2(doc.order.length)}</span><i></i><span>16 : 9 · PREVIEW</span></p>
  <div class="xg" bind:this={xg}>
    <div class="b"><small>BEAT</small>{#each beats as b, i}<button type="button" tabindex="-1" class:on={i === dlg.beat} class:past={i < dlg.beat} title={b.k} onclick={() => { dlg.beat = i; }}><i class="xs"></i></button>{/each}</div>
    <div class="n"><small>LINE</small>{#each line as id (id)}<button type="button" tabindex="-1" class:on={id === dlg.cur} class:past={dlg.trail.includes(id)} title="<{id}>" onclick={() => select(id)}><i class="xs"></i></button>{/each}</div>
  </div>
</div>

<style>
  .st-ax{position:absolute;inset:0;pointer-events:none}
  .st-ax>*{position:absolute}
  .marks{inset:0;width:100%;height:100%;overflow:visible}
  .marks :global(path){fill:none;stroke:var(--strap);stroke-width:3;stroke-linecap:square}
  .marks :global(circle){fill:var(--plate);stroke:var(--strap);stroke-width:1.5}
  .mn{display:flex;align-items:center;gap:8px;margin:0;height:26px;padding:0 11px 0 22px;overflow:hidden;background:var(--plate);
    box-shadow:0 0 0 1px var(--line),0 8px 22px var(--sh);font:500 12.5px/1 "Bodoni Moda","Noto Serif SC",serif;letter-spacing:.04em;color:var(--fg2);white-space:nowrap}
  .mn::before{content:"";position:absolute;left:8px;top:50%;width:7px;height:7px;margin-top:-3.5px;border-radius:50%;box-shadow:inset 0 0 0 1.5px var(--fg3)}
  .mn b{display:flex;align-items:center;gap:6px;font:700 8.5px/1 var(--f-mono);letter-spacing:.2em;color:var(--fg)}
  .mn b::before{content:"";width:7px;height:7px;background:var(--sig,var(--fg))}
  .bars{flex:none;height:9px;background:repeating-linear-gradient(90deg,var(--fg2) 0 2px,transparent 2px 4px)}
  :global(.motion) .mn{animation:mnIn .5s .15s var(--ease) both}
  @keyframes mnIn{from{opacity:0;transform:translateY(8px)}}
  .st-num{color:rgba(var(--acc-rgb),.05);-webkit-text-stroke:1.2px rgba(var(--acc-rgb),.5);font:400 1px/.8 var(--f-serif);letter-spacing:-.02em;white-space:nowrap}
  :global(.motion) .st-num{animation:nIn .8s var(--ease) backwards}
  @keyframes nIn{from{opacity:0;transform:translateY(18px)}}
  .fig{display:flex;align-items:center;gap:10px;margin:0;font:600 9px/1 var(--f-mono);letter-spacing:.24em;color:var(--fg3);white-space:nowrap}
  .fig b{font:500 16px/1 var(--f-serif);letter-spacing:.02em;color:var(--fg)}
  .fig i{width:28px;height:5px;border:0 solid var(--line3);border-width:1px 0}
  .fig:global(.cut) i,.fig:global(.cut) span:last-child{display:none}
  .xg{display:grid;grid-template-columns:auto auto;gap:4px 10px;align-items:start;pointer-events:auto}
  .xg>div{display:grid;justify-items:center;gap:7px}
  .xg small{font:700 7px/1 var(--f-mono);letter-spacing:.2em;color:var(--fg3)}
  .xg button{position:relative;display:block;color:var(--stitch);transition:color .2s,transform .2s var(--ease)}
  .xg .xs{position:absolute;inset:0}
  .xg .b button{width:11px;height:11px;--xw:.8px}
  .xg .n button{width:19px;height:19px;--xw:1.2px}
  .xg button.past{color:var(--peri)}
  .xg button.on{color:var(--acc)}
  .xg button:hover{color:var(--navy);transform:scale(1.15)}
</style>
