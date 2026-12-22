<script>
  import OptCard from './cards/OptCard.svelte';
  import TrigCard from './cards/TrigCard.svelte';
  import BgCard from './cards/BgCard.svelte';
  import AutoCard from './cards/AutoCard.svelte';
  import HeadCard from './cards/HeadCard.svelte';
  import IssuesCard from './cards/IssuesCard.svelte';
  import LangCard from './cards/LangCard.svelte';
  import AudioCard from './cards/AudioCard.svelte';
  import BuildCard from './cards/BuildCard.svelte';
  import MotionCard from './cards/MotionCard.svelte';
  import { dlg, beatsOf } from '../lib/dialogue.svelte.js';
  import { build } from '../lib/build.svelte.js';
  import { docLangs, bgCut, bgIsNone } from '../lib/dlgedit.js';
  import { place } from '../lib/route.js';
  import { pad2 } from '../lib/pages.js';
  import { t } from './copy.js';

  let el = $state();
  const s = $derived(dlg.sheet), n = $derived(dlg.doc?.nodes[dlg.cur]);
  const float = $derived(s?.kind === 'issues' || s?.kind === 'build');
  const close = () => { dlg.sheet = null; };
  function head(){
    const k = s.kind;
    if (k === 'opt') return ['OPTION', pad2(s.i + 1), `<${dlg.cur}>`];
    if (k === 'trig'){ const tr = s.i >= 0 && dlg.doc.triggers[s.i];
      return ['TRIGGER', pad2(s.i < 0 ? dlg.doc.triggers.length : s.i + 1), s.i < 0 ? t('trigT') : t('trigOne', s.i + 1) + (tr ? ' · ' + t('tr_k_' + tr.kind) + ' · ' + place(tr.place) : '')]; }
    if (k === 'bg'){ const x = bgNow(); return ['BACKGROUND', t('bgT'), bgIsNone(x) ? t('bgNone') : bgCut(x) || t('bgUnset')]; }
    if (k === 'auto') return ['AUTO', t('autoL'), `<${dlg.cur}>`];
    if (k === 'head') return ['SCRIPT', t('headT'), (dlg.doc.name || '—') + ' · ' + String(dlg.doc.trader || '').slice(-6)];
    if (k === 'issues') return ['CHECK', t('issT'), dlg.path];
    if (k === 'lang') return ['LANGUAGE', t('lt_addT'), t('lt_have', docLangs(dlg.doc, dlg.added).length)];
    if (k === 'audio') return ['AUDIO', t(s.i === 0 ? 'au_bgmT' : 'au_voT'), `<${dlg.cur}>`];
    if (k === 'build') return ['BUILD', t('buildT'), build.last?.pack || ''];
    if (k === 'motion') return ['MOTION', t('mo_T'), t('mo_sub', `<${dlg.cur}>`, dlg.doc.name || 'NPC')];
    return ['', '', ''];
  }
  const bgNow = () => { const b = beatsOf(n)[dlg.beat]; return (b && b.k !== 'npc' && b.x.bg) || n.bg || ''; };

  function placeIt(){
    if (!el || !s) return;
    const main = el.offsetParent; if (!main) return;
    const mr = main.getBoundingClientRect(), plate = main.querySelector('.plate'), a = main.querySelector(`[data-sheet="${s.kind}:${s.i}"]`) || main.querySelector(`[data-sheet^="${s.kind}:"]`);
    const pr = plate ? plate.getBoundingClientRect() : {right:mr.left + 40, top:mr.top + 40};
    const ar = a ? a.getBoundingClientRect() : {top:pr.top + 40, height:0, right:pr.right};
    const w = el.offsetWidth, h = el.offsetHeight;
    if (float){ el.style.left = Math.max(10, mr.width - w - 30) + 'px'; el.style.top = Math.max(10, mr.height - h - 10) + 'px'; return; }
    let left = Math.max(pr.right, ar.right) - mr.left + 22;
    if (left + w > mr.width - 10) left = Math.max(10, mr.width - w - 10);
    const cy = ar.top + ar.height / 2 - mr.top, top = Math.max(10, Math.min(cy - 24, mr.height - h - 10));
    el.style.left = left + 'px'; el.style.top = top + 'px';
    el.style.setProperty('--ay', (cy - top) + 'px');
    el.style.setProperty('--lw', Math.max(10, left - (ar.right - mr.left) - 6) + 'px');
  }
  $effect(() => { s?.kind; s?.i; dlg.cur; dlg.beat; dlg.snap; placeIt(); });
  $effect(() => { if (!el) return; const ro = new ResizeObserver(placeIt); ro.observe(el); ro.observe(el.offsetParent || el); return () => ro.disconnect(); });
</script>

{#if s && n}
  {@const [k, b, sub] = head()}
  <aside class="sheet" class:float bind:this={el} aria-label={b}>
    <div class="sh-hd"><span class="k">{k}</span><b>{b}</b><span class="sub">{sub}</span>
      <button class="sh-x" type="button" aria-label={t('close')} onclick={close}><svg viewBox="0 0 11 11" aria-hidden="true"><path d="M1.5 1.5l8 8M9.5 1.5l-8 8"/></svg></button></div>
    <div class="sh-body">
      {#if s.kind === 'opt' && n.opts[s.i]}<OptCard o={n.opts[s.i]} i={s.i} />
      {:else if s.kind === 'trig'}<TrigCard i={s.i} />
      {:else if s.kind === 'bg'}<BgCard />
      {:else if s.kind === 'auto'}<AutoCard {n} />
      {:else if s.kind === 'head'}<HeadCard />
      {:else if s.kind === 'issues'}<IssuesCard />
      {:else if s.kind === 'lang'}<LangCard />
      {:else if s.kind === 'audio'}<AudioCard bgm={s.i === 0} />
      {:else if s.kind === 'build'}<BuildCard />
      {:else if s.kind === 'motion'}<MotionCard {n} />{/if}
    </div>
  </aside>
{/if}

<style>
  .sheet{position:absolute;z-index:8;left:0;top:0;width:372px;max-height:calc(100% - 20px);display:grid;grid-template-rows:auto minmax(0,1fr);background:var(--plate);
    box-shadow:0 0 0 1px var(--line2),0 26px 60px var(--sh)}
  :global(.motion) .sheet{animation:shOpen .5s var(--ease) both}
  @keyframes shOpen{from{opacity:0;transform:translateX(-28px);clip-path:inset(0 100% 0 0)}to{clip-path:inset(-60px -80px -80px -400px)}}
  .sheet::before{content:"";position:absolute;right:100%;top:var(--ay,22px);width:var(--lw,18px);height:1px;background:var(--acc)}
  .sheet::after{content:"";position:absolute;right:calc(100% + var(--lw,18px) - 4px);top:calc(var(--ay,22px) - 3px);width:7px;height:7px;border-radius:50%;background:var(--acc)}
  .sheet.float::before,.sheet.float::after{display:none}
  .sh-hd{display:flex;align-items:center;gap:10px;height:32px;padding-right:4px;background:var(--tag);color:var(--tag-ink);min-width:0}
  .sh-hd .k{align-self:stretch;display:flex;align-items:center;padding:0 10px;background:var(--acc-fill);color:var(--acc-ink);font:700 8.5px/1 var(--f-mono);letter-spacing:.22em}
  .sh-hd b{font:800 15px/1 var(--f-ui);white-space:nowrap}
  .sh-hd .sub{flex:1;min-width:0;font:500 11px/1.4 var(--f-zh);opacity:.7;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
  .sh-x{width:28px;height:28px;display:grid;place-items:center;opacity:.75}
  .sh-x:hover{opacity:1}
  .sh-x svg{width:11px;height:11px;stroke:currentColor;fill:none;stroke-width:1.4}
  .sh-body{position:relative;overflow-y:auto;padding:12px 14px 14px}
  .sheet :global(.sh-h4){margin:16px 0 8px;font:700 11.5px/1.35 var(--f-zh);color:var(--fg)}
  .sheet :global(.sh-h4:first-child){margin-top:2px}
  .sheet :global(.sh-note){margin:10px 0 0;font:11px/1.55 var(--f-zh);color:var(--fg3)}
  .sheet :global(.say){margin:12px 0 0;padding:7px 9px;border-left:2px solid var(--ok);background:color-mix(in srgb,var(--ok) 8%,transparent);font:11.5px/1.55 var(--f-zh);color:var(--fg2)}
  .sheet :global(.say.info){border-left-color:var(--acc);background:rgba(var(--acc-rgb),.08)}
  .sheet :global(.say.bad){border-left-color:var(--bad);background:color-mix(in srgb,var(--bad) 8%,transparent);color:var(--bad)}
  .sheet :global(.say.warn){border-left-color:var(--warn);background:color-mix(in srgb,var(--warn) 9%,transparent)}
  .sheet :global(.say button){margin-left:6px;font:600 11px/1 var(--f-zh);color:var(--acc-hi);border-bottom:1px solid currentColor}
  .sheet :global(.sw2){display:flex;flex-wrap:wrap;gap:5px}
  .sheet :global(.sw2 button){height:26px;padding:0 10px;box-shadow:0 0 0 1px var(--line2);font:600 12px/1 var(--f-zh);color:var(--fg2)}
  .sheet :global(.sw2 button:hover){color:var(--fg);box-shadow:0 0 0 1px var(--line3)}
  .sheet :global(.sw2 button[aria-pressed="true"]){background:var(--acc-fill);color:var(--acc-ink);box-shadow:none}
  .sheet :global(.trow){display:flex;align-items:center;gap:10px;width:100%;padding:9px 10px;margin-bottom:6px;text-align:left;background:var(--paper);box-shadow:0 0 0 1px var(--line2)}
  .sheet :global(.trow:hover){box-shadow:0 0 0 1px var(--line3)}
  .sheet :global(.trow.cur){box-shadow:0 0 0 2px var(--acc)}
  .sheet :global(.trow b){display:block;font:600 12.5px/1.35 var(--f-zh);color:var(--fg)}
  .sheet :global(.trow small){display:block;margin-top:3px;font:500 11px/1.4 var(--f-zh);color:var(--fg3)}
  .sheet :global(.trow .n){margin-left:auto;font:600 10px/1 var(--f-mono);color:var(--fg3)}
  .sheet :global(.how){display:block;width:100%;padding:8px 10px;margin-bottom:5px;text-align:left;background:var(--paper);box-shadow:0 0 0 1px var(--line2);font:12.5px/1.35 var(--f-zh);color:var(--fg2)}
  .sheet :global(.how:hover){box-shadow:0 0 0 1px var(--line3);color:var(--fg)}
  .sheet :global(.how[aria-pressed="true"]){background:var(--acc-fill);color:var(--acc-ink);box-shadow:none}
  .sheet :global(.fld){display:grid;gap:5px;margin-top:9px}
  .sheet :global(.fld>i){font:600 10.5px/1.2 var(--f-zh);font-style:normal;color:var(--fg3)}
  .sheet :global(.inp){width:100%;height:30px;padding:0 9px;background:var(--paper);border:1px solid var(--line2);color:var(--fg);font:12.5px/1 var(--f-ui);outline:none}
  .sheet :global(.inp:focus){border-color:var(--acc)}
  .sheet :global(.inp.bad),.sheet :global(.inp:invalid){border-color:var(--bad)}
  .sheet :global(.inp option),.sheet :global(.inp optgroup){background:var(--plate);color:var(--fg)}
  .sheet :global(.qrow){display:flex;align-items:center;gap:10px;margin-top:8px;min-width:0}
  .sheet :global(.qrow .inp){flex:1 1 0;min-width:0}
  .sheet :global(.xyz){display:grid;grid-template-columns:repeat(3,minmax(0,1fr));gap:6px}
  .sheet :global(.sh-more){margin-top:12px;box-shadow:0 0 0 1px var(--line)}
  .sheet :global(.sh-more summary){padding:8px 10px;font:600 12px/1.3 var(--f-zh);color:var(--fg2);cursor:pointer}
  .sheet :global(.sh-more summary em){font-style:normal;font-weight:400;font-size:11px;color:var(--fg3);margin-left:6px}
  .sheet :global(.sh-more>div){padding:0 10px 10px}
  .sheet :global(.sh-acts){display:flex;gap:18px;margin-top:14px}
  .sheet :global(.lnk){display:inline-flex;align-items:center;gap:6px;padding:6px 0;font:600 12px/1 var(--f-zh);color:var(--fg);border-bottom:1px solid var(--line3)}
  .sheet :global(.lnk:hover){color:var(--acc-hi);border-color:var(--acc)}
  .sheet :global(.lnk.del){color:var(--bad);border-color:transparent}
  .sheet :global(.oc-add){display:flex;align-items:center;width:100%;height:32px;margin-top:4px;padding:0 12px;border:1px dashed var(--line3);font:600 12px/1 var(--f-zh);color:var(--fg2);transition:color .2s,border-color .2s}
  .sheet :global(.oc-add:hover){color:var(--acc-hi);border-color:var(--acc)}
  .sheet :global(.ta){display:block;width:100%;min-height:34px;resize:none;overflow:hidden;padding:7px 10px;background:var(--paper);border:1px solid var(--line2);color:var(--fg);font:13px/1.65 var(--f-zh);outline:none;field-sizing:content}
  .sheet :global(.ta:focus){border-color:var(--acc);box-shadow:0 0 0 3px rgba(var(--acc-rgb),.12)}
  .sheet :global(.ta-orig){margin:0 0 8px;padding:7px 10px;border-left:2px solid var(--line3);background:var(--ink2);font:12.5px/1.55 var(--f-zh);color:var(--fg2)}
  .sheet :global(.ta-orig i){display:block;margin-bottom:4px;font:600 8.5px/1 var(--f-mono);font-style:normal;letter-spacing:.18em;color:var(--fg3)}
  .sheet :global(.go){flex:none;display:inline-flex;align-items:center;gap:7px;height:28px;padding:0 4px;font:600 12px/1 var(--f-zh);color:var(--acc-hi)}
  .sheet :global(.go svg){width:18px;height:10px;fill:none;stroke:currentColor;stroke-width:1.4;transition:transform .2s}
  .sheet :global(.go:hover svg){transform:translateX(3px)}
  .sheet :global(.ib2){height:30px;display:grid;place-items:center;color:var(--fg2);box-shadow:0 0 0 1px var(--line2);font:600 12px/1 var(--f-mono);transition:color .2s,box-shadow .2s}
  .sheet :global(.ib2:hover:not(:disabled)){color:var(--acc-hi);box-shadow:0 0 0 1px var(--acc)}
  .sheet :global(.ib2.del:hover){color:var(--bad);box-shadow:0 0 0 1px var(--bad)}
  .sheet :global(.sh-del){margin-top:14px;padding:4px 0;font:12px/1 var(--f-zh);color:var(--bad)}
  .sheet :global(.sh-del:hover){text-decoration:underline}
  @media (max-width:860px){.sheet{left:8px!important;right:8px;width:auto;top:auto!important;bottom:8px;max-height:72%}.sheet::before,.sheet::after{display:none}}
</style>
