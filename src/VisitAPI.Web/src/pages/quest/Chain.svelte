<script module>
  import { panzoom, drag } from '../chapter/pan.svelte.js';
  const pz = panzoom(), G = pz.V;
  let seen = null;
</script>

<script>
  import { untrack } from 'svelte';
  import { Q, qname, qtrader, depths, qedgesUp, chainOf, addPrereq, hasDlg } from '../../shared/quest/index.js';
  import { toast } from '../../lib/shell.svelte.js';
  import { P, pick, newQuest, delQuest, reloadAsk } from './page.svelte.js';
  import { M, toggle } from './menu.svelte.js';
  import Menu from './Menu.svelte';
  import Slip from './Slip.svelte';
  import { t } from './copy.js';

  const W = 216, DX = 268, DY = 112, X0 = 34, Y0 = 40;
  let box = $state(), cord = $state(null);
  const dir = $derived(String(Q.db.dir || '').split(/[\\/]/).filter(Boolean).at(-1) || 'db');
  const V = $derived.by(() => {
    Q.rev;
    const D = Q.db, dep = depths(), ids = Object.keys(D.quests), cols = {}, pos = {};
    ids.forEach(id => (cols[dep[id] || 0] ??= []).push(id));
    Object.entries(cols).forEach(([c, L]) => L.forEach((id, i) => { pos[id] = {x:X0 + c * DX, y:Y0 + i * DY}; }));
    const bad = new Set((D.issues || []).filter(e => e.level === 'err').map(e => e.questId));
    const chain = P.chain && Q.cur ? chainOf(Q.cur) : null;
    const nodes = ids.map(id => { const q = D.quests[id];
      return {id, p:pos[id], lv:dep[id] || 0, name:qname(q), type:q.type || '', trader:qtrader(q.traderId), obj:(q.conditions?.AvailableForFinish || []).length,
        rew:(q.rewards?.Success || []).length, dlg:hasDlg(id), root:!qedgesUp(id).some(x => D.quests[x]), bad:bad.has(id), dim:!!chain && !chain.has(id)}; });
    const edges = [];
    ids.forEach(id => qedgesUp(id).filter(x => pos[x]).forEach((from, k) => {
      const f = pos[from], to = pos[id], sx = f.x + W, sy = f.y + 18, tx = to.x, ty = to.y + 18, mx = sx + Math.max(20, (tx - sx) / 2) + k * 8;
      edges.push({from, to:id, d:`M${sx},${sy} H${mx} V${ty} H${tx}`, mx, tx, ty, on:id === Q.cur || from === Q.cur});
    }));
    const rails = Object.keys(cols).map(c => ({c:+c, n:cols[c].length, x:X0 + c * DX - 14, cur:cols[c].includes(Q.cur)}));
    const ext = ids.length ? {x0:Math.min(...ids.map(i => pos[i].x)) - 16, y0:Math.min(...ids.map(i => pos[i].y)) - 40,
      x1:Math.max(...ids.map(i => pos[i].x + W)), y1:Math.max(...ids.map(i => pos[i].y + 92))} : null;
    const iss = D.issues || [];
    return {nodes, edges, rails, ext, issues:iss.length, errs:iss.filter(e => e.level === 'err').length};
  });

  function fit(){
    const e = V.ext; if (!e || !box) return;
    const r = box.getBoundingClientRect(); if (r.width < 80) return;
    const Wd = r.width - 58, H = r.height - 40;
    const s = Math.max(.62, Math.min(1, Math.min(Wd / (e.x1 - e.x0), H / (e.y1 - e.y0))));
    G.s = s;
    G.x = 26 + Math.max(0, (Wd - (e.x1 - e.x0) * s) / 2) - e.x0 * s;
    G.y = 20 + Math.max(0, (H - (e.y1 - e.y0) * s) / 2) - e.y0 * s;
  }
  const nCards = $derived(V.nodes.length), nCols = $derived(V.rails.length);
  $effect(() => { const db = Q.db; if (box && seen !== db){ seen = db; fit(); } });
  $effect(() => { if (!box) return; const ro = new ResizeObserver(() => fit()); ro.observe(box); return () => ro.disconnect(); });
  $effect(() => { nCards; nCols; untrack(fit); });
  const down = e => { if (!e.target.closest('.wo-cw, .wo-tools, .gnm, .wo-hang, .gslip, .wo-slip')) pz.down(e); };
  function pull(e, from){
    e.preventDefault(); e.stopPropagation();
    const r = box.getBoundingClientRect(), p = V.nodes.find(n => n.id === from).p, x0 = p.x + W, y0 = p.y + 18;
    const pt = ev => [(ev.clientX - r.left - G.x) / G.s, (ev.clientY - r.top - G.y) / G.s];
    cord = {x0, y0, x:x0, y:y0};
    drag(ev => { const [x, y] = pt(ev); cord = {x0, y0, x, y}; }, ev => {
      cord = null;
      const to = document.elementFromPoint(ev.clientX, ev.clientY)?.closest('[data-wq]')?.dataset.wq;
      if (!to) return;
      const [msg, changed] = addPrereq(from, to);
      toast(msg, changed ? 'ok' : 'bad');
    });
  }
</script>

<!-- svelte-ignore a11y_no_static_element_interactions -->
<div class="wo-graph" class:panning={G.panning} bind:this={box} onpointerdown={down} onwheel={e => pz.wheel(e, box)}>
  <div class="gframe" aria-hidden="true"><i></i><i></i><i></i><i></i></div>
  <div class="wo-hang" title={Q.db.dir}><i class="str"></i><div class="wo-drawer"><span class="eye"></span><b>{t('woLib')}</b><small>{dir}\quests</small><span>{V.nodes.length}</span></div></div>
  <div class="wo-tools">
    <button class="pri" type="button" data-tour="q_new" aria-pressed={M.at === 'new'} onclick={() => toggle('new', () => newQuest('new'))}>{t('woNew')}</button>
    <button type="button" onclick={delQuest}>{t('woDel')}</button>
    <span class="sep"></span>
    <button type="button" aria-pressed={P.chain} onclick={() => { P.chain = !P.chain; }}>{t('woChain')}</button>
    <button class="ib" type="button" title={t('woFit')} aria-label={t('woFit')} onclick={fit}>⤢</button>
    <button class="ib rl" type="button" title={t('q_reload')} aria-label={t('q_reload')} onclick={reloadAsk}><svg viewBox="0 0 16 16" aria-hidden="true"><path d="M13 3.5v3h-3M12.6 6.5A5 5 0 1 0 13 10"/></svg></button>
  </div>
  <div class="gnm"><Menu at="new" /></div>
  <div class="gvp" style:transform="translate({G.x}px,{G.y}px) scale({G.s})">
    {#each V.rails as r (r.c)}<div class="gcol" class:cur={r.cur} style:left="{r.x}px"><b>LV.{r.c} · {r.n}</b></div>{/each}
    <svg class="gedge" aria-hidden="true">
      {#each V.edges as e (e.from + '>' + e.to)}
        <g class:on={e.on} data-e="{e.from}>{e.to}"><path d={e.d} /><path d="M{e.mx - 3.5},{e.ty - 3.5} l7,7 M{e.mx + 3.5},{e.ty - 3.5} l-7,7" /><path d="M{e.tx - 11},{e.ty - 4} l6,4 -6,4" /></g>
      {/each}
      {#if cord}<path class="rub" d="M{cord.x0},{cord.y0} H{cord.x0 + 20} V{cord.y} H{cord.x}" />{/if}
    </svg>
    {#each V.nodes as n (n.id)}
      <div class="wo-cw" class:dim={n.dim} style:left="{n.p.x}px" style:top="{n.p.y}px">
        <button class="wo-card" class:root={n.root} class:bad={n.bad} type="button" data-wq={n.id} data-lv={n.lv} aria-current={n.id === Q.cur} onclick={() => pick(n.id)}>
          <span class="qh"><em>{n.type}</em><i>{n.id.slice(0, 8)}</i>{#if n.bad}<b class="er" title={t('woErr')}></b>{/if}</span>
          <span class="qb">{n.name}</span>
          <span class="qs"><span>{t('q_g_obj')} <b>{n.obj}</b></span><span>{t('q_g_rew')} <b>{n.rew}</b></span><span class="tr">{n.trader}</span>{#if n.dlg}<em class="dlg" title={t('q_dlgtag')}>DLG</em>{/if}</span>
          <i class="in"></i>
        </button>
        <!-- svelte-ignore a11y_no_static_element_interactions -->
        <i class="wo-eye" title={t('q_g_drag')} onpointerdown={e => pull(e, n.id)}></i>
      </div>
    {/each}
  </div>
  <button class="gslip" type="button" data-tour="q_stat" class:bad={V.errs > 0} class:ok={!V.issues} aria-expanded={P.slip} title={t('woPeek')} onclick={() => { P.slip = !P.slip; }}>
    <em>{V.errs ? 'ERR' : V.issues ? 'WARN' : 'OK'}</em>{t('woInspect')} {V.issues || '✓'}</button>
  {#if P.slip}<Slip />{/if}
  <span class="ghint">{t('woHint')}</span>
</div>

<style>
  .wo-graph{position:relative;flex:1 1 auto;min-width:0;min-height:0;overflow:hidden;border-left:1px solid var(--line2);cursor:grab;user-select:none;touch-action:none;
    background:linear-gradient(rgba(48,63,104,.05) 1px,transparent 1px) 0 0/26px 26px,linear-gradient(90deg,rgba(48,63,104,.05) 1px,transparent 1px) 0 0/26px 26px,
      linear-gradient(rgba(48,63,104,.11) 1px,transparent 1px) 0 0/130px 130px,linear-gradient(90deg,rgba(48,63,104,.11) 1px,transparent 1px) 0 0/130px 130px,
      color-mix(in srgb,var(--nametag) 22%,var(--paper))}
  .wo-graph.panning{cursor:grabbing}
  .wo-graph::before{content:"";position:absolute;left:0;top:0;bottom:0;width:7px;z-index:2;pointer-events:none;opacity:.7;
    background:repeating-linear-gradient(180deg,var(--line3) 0 1px,transparent 1px 13px) left top/4px 100% no-repeat,repeating-linear-gradient(180deg,var(--line3) 0 1px,transparent 1px 130px) left top/7px 100% no-repeat}
  .gframe{position:absolute;inset:12px;z-index:1;pointer-events:none}
  .gframe i{position:absolute;width:22px;height:22px;border:2px solid var(--line3)}
  .gframe i:nth-child(1){left:0;top:0;border-right:0;border-bottom:0}
  .gframe i:nth-child(2){right:0;top:0;border-left:0;border-bottom:0}
  .gframe i:nth-child(3){left:0;bottom:0;border-right:0;border-top:0}
  .gframe i:nth-child(4){right:0;bottom:0;border-left:0;border-top:0}
  .wo-hang{position:absolute;z-index:3;left:40px;top:0;transform-origin:9px 0;animation:sway 3.4s ease-in-out infinite alternate;cursor:default}
  .wo-hang .str{display:block;width:1px;height:22px;margin-left:9px;background:var(--fg3)}
  .wo-drawer{display:flex;align-items:center;gap:8px;padding:8px 12px 8px 9px;background:var(--plate);box-shadow:inset 0 0 0 1px var(--line3),0 2px 0 var(--line3),0 10px 24px var(--sh);white-space:nowrap}
  .wo-drawer .eye{width:11px;height:11px;border-radius:50%;background:radial-gradient(circle,var(--paper) 0 2px,#b9c0cf 2.4px 3.6px,#7d8496 4px 5px,transparent 5.5px)}
  .wo-drawer b{font:700 8.5px/1 var(--f-mono);letter-spacing:.24em}
  .wo-drawer small{max-width:200px;overflow:hidden;text-overflow:ellipsis;font:500 11px/1 var(--f-zhs);letter-spacing:.12em;color:var(--fg2)}
  .wo-drawer span{margin-left:8px;font:400 20px/1 var(--f-serif)}
  @keyframes sway{from{transform:rotate(-2deg)}to{transform:rotate(1.4deg)}}
  .wo-tools{position:absolute;z-index:3;right:24px;top:22px;display:flex;align-items:center;gap:4px;cursor:default}
  .wo-tools button{display:flex;align-items:center;gap:7px;height:30px;padding:0 10px;background:color-mix(in srgb,var(--plate) 85%,transparent);box-shadow:inset 0 0 0 1px var(--line3);font:600 11px/1 var(--f-zh);color:var(--fg);white-space:nowrap;transition:box-shadow .2s,color .2s}
  .wo-tools button:hover,.wo-tools button[aria-pressed="true"]{color:var(--acc-hi);box-shadow:inset 0 0 0 1px var(--acc)}
  .wo-tools button.pri{background:var(--tag);color:var(--tag-ink);box-shadow:none}
  .wo-tools button.pri:hover,.wo-tools button.pri[aria-pressed="true"]{color:var(--tag-ink);filter:brightness(1.15)}
  .wo-tools .ib{width:30px;padding:0;justify-content:center;font:600 13px/1 var(--f-ui)}
  .wo-tools .rl svg{width:14px;height:14px;fill:none;stroke:currentColor;stroke-width:1.5}
  .wo-tools .sep{width:1px;height:18px;margin:0 4px;background:var(--line2)}
  .gnm{position:absolute;z-index:5;right:24px;top:58px;width:min(440px,70%);cursor:default}
  .gnm :global(.wm){background:var(--plate);box-shadow:0 0 0 1px var(--line3),0 14px 30px var(--sh)}
  .gvp{position:absolute;left:0;top:0;transform-origin:0 0}
  .gedge{position:absolute;left:0;top:0;width:1px;height:1px;overflow:visible;pointer-events:none}
  .gedge g path{fill:none;stroke:var(--fg3);stroke-opacity:.6;stroke-width:1.2;stroke-linejoin:miter;stroke-linecap:square}
  .gedge g.on path{stroke:var(--acc);stroke-opacity:.95;stroke-width:1.8}
  .gedge .rub{fill:none;stroke:var(--acc);stroke-width:1.8;stroke-dasharray:5 4}
  .gcol{position:absolute;top:-30px;height:2400px;width:1px;background:repeating-linear-gradient(180deg,var(--line2) 0 5px,transparent 5px 11px);opacity:.8;pointer-events:none}
  .gcol b{position:absolute;left:0;top:0;padding:4px 8px;background:var(--plate);box-shadow:0 0 0 1px var(--line2);font:600 8.5px/1 var(--f-mono);letter-spacing:.16em;color:var(--fg2);white-space:nowrap}
  .gcol.cur b{background:var(--acc-fill);color:var(--acc-ink);box-shadow:none}
  .wo-cw{position:absolute;width:216px;transition:opacity .2s;cursor:default}
  .wo-cw.dim{opacity:.22}
  .wo-cw.dim:hover{opacity:1}
  .wo-card{position:relative;display:block;width:100%;padding:0;text-align:left;background:var(--plate);box-shadow:0 0 0 1px var(--line2),0 4px 10px var(--sh);transition:box-shadow .15s}
  .wo-card::before{content:"";position:absolute;left:0;top:0;bottom:0;width:3px;background:var(--line2)}
  .wo-card::after{content:"";position:absolute;inset:4px 4px 4px 7px;outline:1px dashed var(--line2);pointer-events:none}
  .wo-card.root::before{background:var(--peri)}
  .wo-card.bad::before{background:var(--bad)}
  .wo-card:hover{box-shadow:0 0 0 1px var(--fg3),0 8px 18px var(--sh)}
  .wo-card[aria-current="true"]{box-shadow:0 0 0 1px var(--acc),0 10px 22px var(--sh)}
  .wo-card[aria-current="true"]::before{background:var(--acc)}
  .qh{display:flex;align-items:center;gap:6px;padding:7px 10px 6px 13px;border-bottom:1px solid var(--line)}
  .qh em{font:700 8px/1 var(--f-mono);font-style:normal;letter-spacing:.18em;padding:3px 6px;background:var(--ink2);color:var(--fg2);text-transform:uppercase}
  .wo-card[aria-current="true"] .qh em{background:var(--acc-fill);color:var(--acc-ink)}
  .qh i{margin-left:auto;font:500 8.5px/1 var(--f-mono);font-style:normal;color:var(--fg3)}
  .qh .er{width:8px;height:8px;border-radius:50%;background:var(--bad)}
  .qb{display:block;padding:7px 10px 2px 13px;font:600 13px/1.3 var(--f-zh);color:var(--fg);white-space:nowrap;overflow:hidden;text-overflow:ellipsis}
  .qs{display:flex;align-items:center;gap:9px;padding:3px 10px 8px 13px;font:600 9px/1.5 var(--f-mono);letter-spacing:.06em;color:var(--fg3);white-space:nowrap}
  .qs b{color:var(--fg2);font-weight:600}
  .qs .tr{min-width:0;overflow:hidden;text-overflow:ellipsis}
  .qs .dlg{margin-left:auto;padding:1px 4px;background:var(--tag);color:var(--tag-ink);font-style:normal;letter-spacing:.1em}
  .in{position:absolute;left:-5px;top:13px;width:9px;height:9px;color:var(--peri);
    background:linear-gradient(45deg,transparent calc(50% - 1px),currentColor calc(50% - 1px) calc(50% + 1px),transparent calc(50% + 1px)),linear-gradient(-45deg,transparent calc(50% - 1px),currentColor calc(50% - 1px) calc(50% + 1px),transparent calc(50% + 1px))}
  .wo-eye{position:absolute;right:-7px;top:12px;width:14px;height:14px;border-radius:50%;cursor:crosshair;touch-action:none;transition:transform .2s;
    background:radial-gradient(circle,var(--paper) 0 2.6px,#b9c0cf 3px 4.4px,#7d8496 4.8px 5.6px,transparent 6px)}
  .wo-cw:has(.wo-card[aria-current="true"]) .wo-eye{background:radial-gradient(circle,var(--paper) 0 2.6px,var(--acc) 3px 5.6px,transparent 6px)}
  .wo-eye:hover{transform:scale(1.25)}
  .gslip{position:absolute;z-index:4;left:24px;bottom:20px;display:flex;align-items:center;gap:8px;height:28px;padding:0 10px;background:var(--plate);box-shadow:inset 0 0 0 1px color-mix(in srgb,var(--warn) 55%,transparent);font:700 11px/1 var(--f-zh);color:var(--warn);white-space:nowrap;cursor:pointer}
  .gslip em{font:700 8px/1.6 var(--f-mono);font-style:normal;letter-spacing:.14em;padding:0 5px;color:#fff;background:var(--warn)}
  .gslip.bad{color:var(--bad);box-shadow:inset 0 0 0 1px color-mix(in srgb,var(--bad) 55%,transparent)}
  .gslip.bad em{background:var(--bad)}
  .gslip.ok{color:var(--ok);box-shadow:inset 0 0 0 1px color-mix(in srgb,var(--ok) 55%,transparent)}
  .gslip.ok em{background:var(--ok)}
  .gslip:hover,.gslip[aria-expanded="true"]{background:var(--ink2)}
  .ghint{position:absolute;z-index:3;right:24px;bottom:22px;max-width:60%;overflow:hidden;text-overflow:ellipsis;white-space:nowrap;font:500 9px/1 var(--f-mono);letter-spacing:.14em;color:var(--fg3);pointer-events:none}
  @media (max-width:1180px){.wo-graph{flex:none;min-height:480px;border-left:0;border-top:1px solid var(--line2)}}
  @media (max-width:1500px){.wo-tools button:not(.pri):not(.ib){padding:0 8px}}
</style>
