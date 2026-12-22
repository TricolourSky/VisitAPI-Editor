<script>
  import { untrack } from 'svelte';
  import RouteHead from './RouteHead.svelte';
  import Pocket from './art/Pocket.svelte';
  import { dlg, select } from '../lib/dialogue.svelte.js';
  import { TW, TH, GX, linkD, bounds, portY0, entryTag, entryLong } from '../lib/route.js';
  import { findHits, renameNode, delNode } from '../lib/dlgedit.js';
  import { nameWhy } from '../lib/dlg.js';
  import { hasNode } from '../lib/trig.js';
  import { toast } from '../lib/shell.svelte.js';
  import { ui } from '../lib/prefs.svelte.js';
  import { pad2 } from '../lib/pages.js';
  import { t } from './copy.js';

  const doc = $derived(dlg.doc), R = $derived(dlg.R);
  const V = $state({x:0, y:0, k:.85});
  let graph, mini, glide = $state(false), panning = $state(false), drag = null, resized = $state(0), MINI = {s:1, ox:0, oy:0};
  let q = $state(''), renaming = $state(null), armed = $state(null), lastTap = {id:'', t:0};
  const hits = $derived(findHits(doc, q)), hitIds = $derived(new Set(hits.map(h => h.n)));
  const gsize = () => graph.getBoundingClientRect();
  const summary = n => n.npc || n.narr.map(x => x.text).join(' ');
  const walked = e => dlg.trail.some((id, i) => i && dlg.trail[i - 1] === e.from && id === e.to);

  function laneView(bi){
    const b = R.bands[bi], g = gsize(), w = Math.max(...b.cols.map((c, ci) => ci * (TW + GX) + TW));
    const k = Math.max(.62, Math.min(.95, (g.width - 70) / w));
    return {k, x:w * k < g.width - 60 ? (g.width - w * k) / 2 : 34, y:38 - b.y * k};
  }
  const centerOn = (id, k = V.k) => { const g = gsize(), p = R.P[id]; return {k, x:g.width / 2 - (p.x + TW / 2) * k, y:g.height / 2 - (p.y + TH / 2) * k}; };
  function inView(id){ const g = gsize(), p = R.P[id], x = p.x * V.k + V.x, y = p.y * V.k + V.y; return x > 14 && y > 14 && x + TW * V.k < g.width - 14 && y + TH * V.k < g.height - 14; }
  function fit(){
    const g = gsize(), b = bounds(doc, R), k = Math.max(.25, Math.min(1.1, (g.width - 80) / b.w, (g.height - 60) / b.h));
    glide = true; Object.assign(V, {k, x:(g.width - b.w * k) / 2 - b.x * k, y:(g.height - b.h * k) / 2 - b.y * k});
  }
  const center = id => { if (R.P[id]){ glide = true; Object.assign(V, centerOn(id)); } };
  $effect(() => { doc; untrack(() => { glide = false; Object.assign(V, laneView(R.own[dlg.cur])); }); });
  let lastLane = null;
  $effect(() => {
    const id = dlg.cur, bi = R.own[id];
    untrack(() => {
      if (lastLane != null && R.P[id] && !inView(id)){
        const v = bi !== lastLane ? laneView(bi) : centerOn(id), g = gsize(), c = centerOn(id, v.k), x = R.P[id].x * v.k + v.x, y = R.P[id].y * v.k + v.y;
        if (x < 14 || x + TW * v.k > g.width - 14) v.x = c.x;
        if (y < 14 || y + TH * v.k > g.height - 14) v.y = c.y;
        glide = true; Object.assign(V, v);
      }
      lastLane = bi;
    });
  });
  $effect(() => { dlg.map; untrack(() => queueMicrotask(fit)); });
  function goLane(i){ const b = R.bands[i]; select(b.root ?? b.cols[0][0]); glide = true; Object.assign(V, laneView(i)); }

  function down(e){
    if (e.button !== 0 || e.target.closest('.mini, .tl-act, .tl-in')) return;
    graph.setPointerCapture(e.pointerId);
    drag = {id:e.target.closest('.tl')?.dataset.id, sx:e.clientX, sy:e.clientY, ox:V.x, oy:V.y, moved:false};
  }
  function move(e){
    if (!drag) return;
    const dx = e.clientX - drag.sx, dy = e.clientY - drag.sy;
    if (!drag.moved && Math.hypot(dx, dy) < 4) return;
    drag.moved = panning = true; glide = false; V.x = drag.ox + dx; V.y = drag.oy + dy;
  }
  function up(){
    const d = drag; drag = null; panning = false;
    if (!d || d.moved || !d.id) return;
    const now = performance.now(), dbl = lastTap.id === d.id && now - lastTap.t < 400;
    lastTap = dbl ? {id:'', t:0} : {id:d.id, t:now};
    if (dbl) renaming = d.id; else select(d.id);
  }
  function rename(old, neo, ok){
    if (renaming !== old) return;
    renaming = null;
    neo = neo.trim().replace(/\s+/g, '_');
    if (!ok || !neo || neo === old) return;
    const why = nameWhy(neo);
    if (why){ toast(t(why, neo), 'bad'); return; }
    if (hasNode(doc, neo)){ toast(t('nameTaken', neo), 'bad'); return; }
    renameNode(doc, old, neo);
    dlg.trail = dlg.trail.map(k => k === old ? neo : k);
    if (dlg.cur === old) dlg.cur = neo;
  }
  function del(id){
    if (doc.order.length < 2){ toast(t('delLast'), 'bad'); return; }
    if (armed !== id){ armed = id; toast(t('delArm', id)); setTimeout(() => { if (armed === id) armed = null; }, 3000); return; }
    armed = null; delNode(doc, id); dlg.sheet = null;
    dlg.trail = dlg.trail.filter(k => k !== id);
    if (dlg.cur === id){ dlg.cur = dlg.trail.at(-1) || doc.order[0]; dlg.beat = 0; }
  }
  const focus = el => { el.focus(); el.select(); };
  $effect(() => {
    const wheel = e => {
      e.preventDefault();
      const r = gsize(), mx = e.clientX - r.left, my = e.clientY - r.top, k = Math.max(.25, Math.min(1.8, V.k * Math.exp(-e.deltaY * .0015)));
      glide = false; Object.assign(V, {x:mx - (mx - V.x) * (k / V.k), y:my - (my - V.y) * (k / V.k), k});
    };
    graph.addEventListener('wheel', wheel, {passive:false});
    const ro = new ResizeObserver(() => { resized++; });
    ro.observe(graph);
    return () => { graph.removeEventListener('wheel', wheel); ro.disconnect(); };
  });

  $effect(() => {
    ui.skin; resized;
    const ctx = mini.getContext('2d'), d = Math.min(2, devicePixelRatio || 1), W = 160, H = 90, cs = getComputedStyle(graph), col = k => cs.getPropertyValue(k).trim();
    if (mini.width !== W * d){ mini.width = W * d; mini.height = H * d; }
    ctx.setTransform(d, 0, 0, d, 0, 0); ctx.clearRect(0, 0, W, H);
    const b = bounds(doc, R), s = Math.min((W - 14) / b.w, (H - 14) / b.h), ox = (W - b.w * s) / 2 - b.x * s, oy = (H - b.h * s) / 2 - b.y * s;
    MINI = {s, ox, oy};
    doc.order.forEach(id => {
      const p = R.P[id]; if (!p) return;
      ctx.fillStyle = id === dlg.cur ? col('--acc') : dlg.trail.includes(id) ? col('--fg2') : col('--line3');
      ctx.fillRect(ox + p.x * s, oy + (p.y + 14) * s, Math.max(2, TW * s), Math.max(2, 34 * s));
    });
    const g = gsize();
    ctx.strokeStyle = col('--acc'); ctx.lineWidth = 1;
    ctx.strokeRect(ox - V.x / V.k * s + .5, oy - V.y / V.k * s + .5, g.width / V.k * s, g.height / V.k * s);
  });
  function miniGo(e){
    e.stopPropagation();
    const r = mini.getBoundingClientRect(), g = gsize(), wx = (e.clientX - r.left - MINI.ox) / MINI.s, wy = (e.clientY - r.top - MINI.oy) / MINI.s;
    glide = true; Object.assign(V, {x:g.width / 2 - wx * V.k, y:g.height / 2 - wy * V.k});
  }
</script>

<section class="route">
  <RouteHead bind:q {hits} {fit} {goLane} {center} />
  <div class="graph" class:panning bind:this={graph} role="presentation" onpointerdown={down} onpointermove={move} onpointerup={up} onpointercancel={up}>
    <div class="world" class:glide style:transform="translate({V.x}px,{V.y}px) scale({V.k})">
      <Pocket />
      <svg class="links" width="10" height="10" aria-hidden="true">
        {#each R.edges as e}
          <path class:when={e.k === 'when'} class:back={R.P[e.to].x <= R.P[e.from].x} class:trail={walked(e)} class:on={e.from === dlg.cur || e.to === dlg.cur} d={linkD(R, e)} />
        {/each}
      </svg>
      {#each R.bands as b, i}
        <div class="lanelbl" style:top="{b.y}px"><span class="no">{pad2(i + 1)}</span>{#if b.root}<b>&lt;{b.root}&gt;</b>{/if}
          {#each b.root ? R.entry.filter(e => e.node === b.root).map(entryLong) : [t('orphan')] as p, j}{#if j}<span class="bs">/</span>{/if}<span>{p}</span>{/each}</div>
      {/each}
      {#each doc.order as id (id)}
        {@const n = doc.nodes[id]}
        {@const ents = R.entry.filter(e => e.node === id)}
        {@const rows = R.rows[id]}
        <div class="tl" class:on={id === dlg.cur} class:trail={dlg.trail.includes(id)} class:hit={q.trim() && hitIds.has(id)} class:dim={q.trim() && !hitIds.has(id)} data-id={id}
          title={[summary(n), ...n.opts.map((o, i) => `${i + 1}. ${o.t}`)].join('\n')} style:left="{R.P[id].x}px" style:top="{R.P[id].y}px">
          <span class="tl-k" class:e={ents.length}>{ents.length ? entryTag(ents[0]) : pad2(doc.order.indexOf(id) + 1)}</span>
          <div class="tl-p">
            {#if renaming === id}<input class="tl-in" value={id} use:focus spellcheck="false" aria-label={t('tRen')}
              onkeydown={e => { e.stopPropagation(); if (e.key === 'Enter') rename(id, e.currentTarget.value, true); else if (e.key === 'Escape') rename(id, '', false); }}
              onblur={e => rename(id, e.currentTarget.value, true)} />
            {:else}<b>{id}</b>{/if}
            {#if id === dlg.cur && renaming !== id}
              <span class="tl-act">
                <button type="button" title={t('tRen')} aria-label={t('tRen')} onclick={() => { renaming = id; }}><svg viewBox="0 0 12 12" aria-hidden="true"><path d="M1.5 10.5l.8-2.6 6-6 1.8 1.8-6 6zM7.4 2.8l1.8 1.8"/></svg></button>
                <button type="button" class:arm={armed === id} title={t('tDel')} aria-label={t('tDel')} onclick={() => del(id)}><svg viewBox="0 0 11 11" aria-hidden="true"><path d="M1.5 1.5l8 8M9.5 1.5l-8 8"/></svg></button>
              </span>
            {:else}<span class="n">{n.opts.length}</span>{/if}
          </div>
          {#if ents.length}<i class="hx"></i>{:else}<i class="dm"><i class="xs"></i></i>{/if}
          <div class="tl-s">{summary(n)}</div>
          {#each rows as r, ri}{#if r.to && hasNode(doc, r.to)}<i class="tl-po" style:top="{(portY0(ri, rows.length) - 3).toFixed(1)}px"></i>{/if}{/each}
        </div>
      {/each}
    </div>
    <div class="ghint">{t('ghint')}</div>
    <canvas class="mini" bind:this={mini} width="160" height="90" aria-label="Minimap" onpointerdown={miniGo}></canvas>
  </div>
</section>

<style>
  .route{grid-area:route;position:relative;display:grid;grid-template-rows:58px minmax(0,1fr);min-height:0;min-width:0;isolation:isolate;
    background:repeating-linear-gradient(135deg,rgba(255,255,255,.022) 0 1px,transparent 1px 5px),linear-gradient(180deg,var(--char) 0%,var(--char2) 100%);
    color:var(--fg);
    --paper:var(--char); --line:rgba(233,238,250,.08); --line2:rgba(233,238,250,.16); --line3:rgba(233,238,250,.3);
    --fg:#eef2fb; --fg2:#bcc4d8; --fg3:#8e96ad; --acc-hi:#a9bcf5; --sh:rgba(0,0,0,.34)}
  .route::before{content:"";position:absolute;left:7px;top:0;bottom:0;z-index:-1;border-left:1px dashed rgba(233,238,250,.16);pointer-events:none}
  .route::after{content:"";position:absolute;right:17px;bottom:120px;width:12px;height:120px;z-index:-1;pointer-events:none;opacity:.8;
    background:url("data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' width='12' height='20'%3E%3Cpath d='M2 2l8 8M10 2l-8 8' stroke='%238B9CBA' stroke-width='1.4'/%3E%3C/svg%3E") center top/12px 20px repeat-y}
  :global(:root[data-skin="crimson"]) .route::after{background-image:url("data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' width='12' height='20'%3E%3Cpath d='M2 2l8 8M10 2l-8 8' stroke='%23C39AA3' stroke-width='1.4'/%3E%3C/svg%3E")}
  .graph{position:relative;overflow:hidden;cursor:grab;touch-action:none}
  .graph.panning{cursor:grabbing}
  .world{position:absolute;left:0;top:0;transform-origin:0 0}
  .world.glide{transition:transform .65s var(--ease)}
  .links{position:absolute;left:0;top:0;overflow:visible;pointer-events:none}
  .links path{fill:none;stroke:var(--peri);stroke-width:2;stroke-linejoin:round;opacity:.5;transition:stroke .3s,opacity .3s}
  .links path.when{stroke-dasharray:5 4}
  .links path.back{stroke-dasharray:3 5;opacity:.4}
  .links path.trail{stroke:var(--stitch);opacity:.85;stroke-width:2.4}
  .links path.on{stroke:#fff;opacity:1;stroke-width:2.6;stroke-dasharray:8 6}
  :global(.motion) .links path.on{animation:flow .7s linear infinite}
  @keyframes flow{to{stroke-dashoffset:-14}}
  .lanelbl{position:absolute;left:0;display:flex;gap:9px;align-items:baseline;font:600 9px/1 var(--f-mono);letter-spacing:.14em;color:var(--fg3);white-space:nowrap;pointer-events:none}
  .lanelbl::before{content:"";position:absolute;left:-4000px;right:-4000px;top:-14px;height:1px;background:var(--line)}
  .lanelbl .no{font:400 22px/1 var(--f-serif);letter-spacing:0;color:var(--fg)}
  .lanelbl .no::before{content:"";display:inline-block;width:6px;height:6px;margin:0 7px 5px 0;background:var(--acc)}
  .lanelbl b{color:var(--acc-hi);font-weight:700}
  .lanelbl .bs{opacity:.5}
  .tl{position:absolute;width:180px;height:64px;cursor:pointer;user-select:none;transition:opacity .25s}
  .tl-k{position:absolute;left:16px;top:0;height:13px;display:flex;align-items:center;font:600 8px/1 var(--f-mono);letter-spacing:.16em;color:var(--fg3);white-space:nowrap}
  .tl-k.e{color:var(--acc-hi)}
  .tl-p{position:absolute;left:14px;right:0;top:14px;height:34px;display:flex;align-items:center;gap:8px;padding:0 9px 0 22px;background:var(--plate);
    box-shadow:0 8px 18px var(--sh);transition:box-shadow .25s;--fg:var(--ink-fg);--fg2:var(--ink-fg2);--fg3:var(--ink-fg3);--acc-hi:var(--acc)}
  .tl-p b{font:800 16px/1 var(--f-ui);letter-spacing:.01em;color:var(--fg);overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
  .tl-p .n{margin-left:auto;font:600 9px/1 var(--f-mono);color:var(--fg3)}
  .tl-act{margin-left:auto;display:inline-flex;gap:2px}
  .tl-act button{width:20px;height:20px;display:grid;place-items:center;color:var(--fg2);transition:color .2s,background .2s}
  .tl-act button:hover{color:var(--acc-hi);background:var(--ink2)}
  .tl-act button.arm{color:#fff;background:var(--bad)}
  .tl-act svg{width:11px;height:11px;fill:none;stroke:currentColor;stroke-width:1.5}
  .tl-in{flex:1;min-width:0;height:24px;padding:0 4px;border:1px solid var(--acc);background:var(--plate);color:var(--fg);font:800 15px/1 var(--f-ui);outline:none}
  .hx{position:absolute;left:2px;top:19px;width:24px;height:24px;background:var(--acc);box-shadow:0 0 0 2px var(--char)}
  .hx::after{content:"";position:absolute;left:50%;top:50%;width:8px;height:8px;margin:-4px 0 0 -4px;border-radius:50%;box-shadow:inset 0 0 0 2px #fff}
  .dm{position:absolute;left:8px;top:25px;width:12px;height:12px;background:var(--plate);box-shadow:inset 0 0 0 1.5px var(--ink-fg2);color:var(--ink-fg2)}
  .dm .xs{position:absolute;inset:2px;--xw:.7px}
  .tl-s{position:absolute;left:16px;right:0;top:51px;font:10.5px/1.2 var(--f-zh);color:var(--fg3);white-space:nowrap;overflow:hidden;text-overflow:ellipsis}
  .tl-po{position:absolute;right:-3px;width:6px;height:6px;background:var(--fg2)}
  .tl:hover .tl-p{box-shadow:0 0 0 1px var(--line3),0 12px 26px var(--sh)}
  .tl.on .tl-k{color:var(--acc-hi)}
  .tl.on .tl-p{box-shadow:0 0 0 2px var(--acc),0 12px 28px rgba(0,0,0,.4)}
  .tl.on .dm{background:var(--acc);box-shadow:inset 0 0 0 1.5px var(--acc);color:#fff}
  .tl.on .tl-po{background:var(--acc)}
  .tl.trail:not(.on) .tl-k::after{content:" · VISITED";opacity:.7}
  .tl.trail:not(.on) .dm{box-shadow:inset 0 0 0 1.5px var(--acc);color:var(--acc)}
  .tl.hit .tl-p{box-shadow:0 0 0 2px var(--warn)}
  .tl.dim{opacity:.28}
  .ghint{position:absolute;left:14px;bottom:10px;font:500 10.5px/1 var(--f-zh);color:var(--fg3);pointer-events:none;padding:4px 0;background:linear-gradient(90deg,var(--paper) 70%,transparent)}
  :global(.mapmode) .ghint{left:30px}
  .mini{position:absolute;right:30px;bottom:10px;width:160px;height:90px;background:var(--char2);box-shadow:0 0 0 1px var(--line2),0 10px 24px var(--sh);cursor:pointer}
  @media (max-width:860px){.route{height:62vh;min-height:380px}.ghint{display:none}}
</style>
