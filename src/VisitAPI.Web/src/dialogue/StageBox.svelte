<script>
  import Edit from './Edit.svelte';
  import { dlg, select, toggleSheet, sheetOn } from '../lib/dialogue.svelte.js';
  import { isReserved, qids } from '../lib/dlg.js';
  import { setTr, swapBeat, delBeat, jumpHow, voiceOrphan, motionOrphan, isExt } from '../lib/dlgedit.js';
  import { moHas } from '../lib/motion.js';
  import { optActs } from '../lib/optrules.js';
  import { hasNode } from '../lib/trig.js';
  import { qshort, qname, doneLabel } from '../lib/questref.svelte.js';
  import { drawerEdit } from './drawer/qdraw.svelte.js';
  import { t } from './copy.js';

  let { n, beats, beat } = $props();
  const doc = $derived(dlg.doc), it = $derived(beats[beat]), last = $derived(beat === beats.length - 1);
  const tl = $derived(dlg.tl);
  const tx = (host, key, orig) => ({get:() => tl ? host[key]?.[tl] ?? '' : orig(), set:v => { if (tl) setTr(host, key, tl, v); else orig(v); }});
  const npcTx = $derived(tx(n, 'npcTr', v => v == null ? n.npc : (n.npc = v)));
  const sts = s => s.map(i => t('st' + i)).join('/');
  function chips(o){
    const c = [];
    optActs(o).forEach(a => qids(a.q).forEach(q => c.push(['act', t('a_' + a.kind) + ' · ' + qshort(q), q])));
    if (o.setst) c.push(['x', t('c_ss', qshort(o.setst.q), t('st' + o.setst.v)), o.setst.q]);
    [o.gate, o.gate2].filter(Boolean).forEach(g => c.push(['when', t('g_chip_' + g.kind, qshort(g.q), sts(g.s)), g.q]));
    if (o.ifvar) c.push(['when', t('c_ifvar', o.ifvar.n + '=' + o.ifvar.v)]);
    if (o.done){ const l = doneLabel(o.done); c.push(['when', t('c_done', l.length > 12 ? l.slice(0, 12) + '…' : l)]); }
    if (o.always) c.push(['when', t('c_always')]);
    if (o.ifitems) c.push(['when', t('c_items')]);
    if (o.once) c.push(['when', t('c_once')]);
    if (o.confirm) c.push(['x', t('c_cf', o.confirm.key) + (o.confirm.no ? ' → ' + o.confirm.no : '')]);
    if (o.setvar) c.push(['x', t('c_var', o.setvar.n + '=' + o.setvar.v)]);
    if (o.standing) c.push(['x', t('a_standing') + ' ' + (o.standing.d > 0 ? '+' : '') + o.standing.d]);
    return c;
  }
  const back = () => select(dlg.R.entry.find(e => hasNode(doc, e.node))?.node || doc.order[0]);
  const voice = $derived(it.k === 'npc' ? n.audio : it.x.audio);
  const jhow = $derived(jumpHow(n));
  function move(d){ swapBeat(n, d > 0 ? beat : beat - 1); dlg.beat = beat + d; }
  function del(){ dlg.beat = delBeat(n, beat); }
  function addOpt(){ n.opts.push({t:t('newOpt'), to:null}); dlg.sheet = {kind:'opt', i:n.opts.length - 1}; }
</script>

{#snippet go(to)}
  {#if !to}<button class="ch ch-end" type="button" onclick={() => { dlg.ended = true; }}>{t('end')}</button>
  {:else if hasNode(doc, to)}<button class="ch ch-go" type="button" onclick={() => select(to)}><i class="chev"></i>{to}</button>
  {:else if isReserved(to)}<span class="ch ch-go" title={to}>{t('rsv_' + to.slice(1))}</span>
  {:else if isExt(to)}<span class="ch ch-go" title={t('to_ext_tip', to)}>↗ …{to.slice(18)}</span>
  {:else}<span class="ch ch-bad" title={t('to_bad')}>⚠ {to}</span>{/if}
{/snippet}
{#snippet tools()}
  {@const mute = it.k === 'npc' && !n.npc.trim() && !n.audio}
  {@const orphan = it.k === 'npc' && voiceOrphan(n)}
  <div class="bx-tools">
    <button class="bx-vo" class:on={voice} class:bad={orphan} type="button" title={orphan ? t('vo_orphan', n.audio) : t(mute ? 'vo_noline' : 'vo_t')} disabled={mute} data-sheet="audio:1" aria-expanded={sheetOn('audio', 1)} onclick={() => toggleSheet('audio', 1)}>
      <svg viewBox="0 0 12 12" aria-hidden="true"><path d="M1.5 4.5h2l3-2.5v8l-3-2.5h-2zM8.4 4.2a2.4 2.4 0 0 1 0 3.6M9.8 2.6a4.6 4.6 0 0 1 0 6.8"/></svg><span>{voice || t('vo_none')}</span></button>
    <button type="button" title={t('mv_l')} aria-label={t('mv_l')} disabled={beat <= 0} onclick={() => move(-1)}><svg viewBox="0 0 24 12" aria-hidden="true"><path d="M23 6H2M7 1L2 6l5 5"/></svg></button>
    <button type="button" title={t('mv_r')} aria-label={t('mv_r')} disabled={beat >= beats.length - 1} onclick={() => move(1)}><svg viewBox="0 0 24 12" aria-hidden="true"><path d="M1 6h21M17 1l5 5-5 5"/></svg></button>
    {#if it.k === 'npc' && (moHas(dlg.mo) || dlg.moBad || n.anim || n.voice)}
      {@const mo = [n.anim, n.voice].filter(Boolean)}
      {@const moOrphan = motionOrphan(n)}
      <button class="bx-mo" class:on={mo.length} class:bad={moOrphan || dlg.moBad} type="button"
        title={dlg.moBad ? t('mo_load_bad', dlg.moBad) : moOrphan ? t('mo_orphan', mo.join(' · ')) : t(n.npc.trim() ? 'mo_t' : 'mo_noline')}
        disabled={!n.npc.trim() && !mo.length} data-sheet="motion:-1" aria-expanded={sheetOn('motion')} onclick={() => toggleSheet('motion')}>
        <svg viewBox="0 0 12 12" aria-hidden="true"><path d="M6 1.2a1.5 1.5 0 1 1 0 3 1.5 1.5 0 0 1 0-3zM2.2 5.6l3.8.6 3.8-.6M6 6.2v2.4M6 8.6l-2 2.6M6 8.6l2 2.6"/></svg><span>{mo.join(' · ') || t(dlg.moBad ? 'mo_btn_bad' : 'mo_btn')}</span></button>
    {/if}
    {#if it.k !== 'npc'}<button class="bx-del" type="button" onclick={del}>{t('del')}</button>{/if}
  </div>
{/snippet}

{#key dlg.cur + ':' + beat}
  {#if it.k === 'npc'}
    <div class="st-box" class:xlang={tl}>
      <div class="bx-name">
        {#if tl}<Edit cls="nm" label={t('lt_name', tl.toUpperCase())} ph={doc.name || 'NPC'} {...tx(doc, 'nameTr', v => v == null ? doc.name : (doc.name = v))} />{:else}<b>{doc.name || 'NPC'}</b>{/if}
        <i>{(doc.trader || '').slice(0, 8)}</i></div>
      {@render tools()}
      <Edit cls="bx-text" label={t('beatNpc')} ph={tl ? n.npc || t('phNpc') : t('phNpc')} {...npcTx} />
      <div class="bx-opts">
        {#each n.opts as o, i (o)}
          {@const otx = tx(o, 'tr', v => v == null ? o.t : (o.t = v))}
          <div class="op" class:on={sheetOn('opt', i)} style:--i={Math.min(i, 5)}><span class="op-n">{i + 1}</span>
            <Edit cls="op-t" label={'OPTION ' + (i + 1)} ph={tl ? o.t || t('phOpt') : t('phOpt')} {...otx} />
            <span class="op-c">
              {#each chips(o) as [k, s, q]}
                {#if q && qname(q)}<button class="ch ch-{k} ch-q" type="button" title="{s} · {t('qd_open')}" onclick={() => drawerEdit(q)}>{s}</button>
                {:else}<span class="ch ch-{k}" title={s}>{s}</span>{/if}
              {/each}{@render go(o.to)}
            </span>
            <button class="op-k" type="button" title={t('optMenu')} aria-label={t('optMenu')} data-sheet="opt:{i}" aria-expanded={sheetOn('opt', i)} onclick={() => toggleSheet('opt', i)}>
              <svg viewBox="0 0 16 16" width="14" height="14" fill="currentColor" aria-hidden="true"><rect x="6.9" y="2" width="2.2" height="2.2"/><rect x="6.9" y="6.9" width="2.2" height="2.2"/><rect x="6.9" y="11.8" width="2.2" height="2.2"/></svg></button>
          </div>
        {/each}
        {#if n.jump}
          <div class="bx-auto"><span>↪ {t('autoL')}</span>
            {@render go(n.jump)}
            {#if jhow === 'lost'}<em title={t('auto_lost')}>{t('auto_lost_s')}</em>
            {:else if n.opts.length}<em title={t('autoWarn')}>{t('autoWarn')}</em>
            {:else if jhow === 'flash'}<em title={t('auto_flash')}>{t('auto_flash_s')}</em>{/if}
            <button class="op-k" type="button" title={t('autoT')} aria-label={t('autoT')} data-sheet="auto:-1" aria-expanded={sheetOn('auto')} onclick={() => toggleSheet('auto')}>
              <svg viewBox="0 0 16 16" width="14" height="14" fill="currentColor" aria-hidden="true"><rect x="6.9" y="2" width="2.2" height="2.2"/><rect x="6.9" y="6.9" width="2.2" height="2.2"/><rect x="6.9" y="11.8" width="2.2" height="2.2"/></svg></button></div>
        {/if}
        <div class="op-adds"><button class="op-add" type="button" onclick={addOpt}>{t('addOpt')}</button>
          {#if !n.jump}<button class="op-add op-auto" type="button" data-sheet="auto:-1" onclick={() => toggleSheet('auto')}>{t('autoAdd')}</button>{/if}</div>
      </div>
    </div>
  {:else}
    {@const ntx = tx(it.x, 'tr', v => v == null ? it.x.text : (it.x.text = v))}
    <div class="st-box bx-narr" class:xlang={tl}>
      <div class="bx-tag">{t(it.k === 'narr' ? 'narrTag' : 'postTag')} · {it.i + 1}/{beats.filter(b => b.k === it.k).length}</div>
      {@render tools()}
      <Edit cls="bx-text" label={t(it.k === 'narr' ? 'narrTag' : 'postTag')} ph={tl ? it.x.text || t('phNarr') : t('phNarr')} {...ntx} />
      <div class="bx-cont">
        {#if !last}<button type="button" onclick={() => { dlg.beat = beat + 1; }}>{t('cont')} <i class="chev"></i></button>
        {:else if hasNode(doc, n.jump) && jhow !== 'lost'}<button type="button" onclick={() => select(n.jump)}>{t('autoGo')} <i class="chev"></i> {n.jump}</button>{/if}
      </div>
    </div>
  {/if}
{/key}
{#if dlg.ended}
  <div class="st-end">
    <span class="end-k">END OF DIALOGUE</span><h3>{t('endEn')}</h3><h4>{t('endTitle')}</h4><p>{t('endSub')}</p>
    <div class="end-b"><button class="p1" type="button" onclick={back}>{t('backEntry')} <svg viewBox="0 0 24 12" aria-hidden="true"><path d="M1 6h21M17 1l5 5-5 5"/></svg></button>
      <button class="p2" type="button" onclick={() => { dlg.ended = false; }}>{t('backLine')}</button></div>
  </div>
{/if}

<style>
  .st-box{position:absolute;z-index:2;left:4%;right:4%;bottom:5%;background:linear-gradient(180deg,rgba(7,8,11,.8),rgba(7,8,11,.93));
    border:1px solid rgba(255,255,255,.08);-webkit-backdrop-filter:blur(6px);backdrop-filter:blur(6px);color:#eceef2}
  :global(.motion) .st-box{animation:boxIn .5s var(--ease) both}
  @keyframes boxIn{from{opacity:0;transform:translateY(12px)}}
  .bx-name{position:absolute;left:18px;top:-13px;display:flex;height:26px}
  .bx-name b,.bx-name :global(.nm){display:flex;align-items:center;padding:0 18px 0 12px;background:var(--acc-fill);color:var(--acc-ink);font:800 12px/1 var(--f-ui);letter-spacing:.18em;
    clip-path:polygon(0 0,100% 0,calc(100% - 10px) 100%,0 100%)}
  .bx-name i{display:flex;align-items:center;padding:0 12px 0 14px;margin-left:-8px;background:rgba(0,0,0,.82);color:rgba(255,255,255,.55);font:500 10px/1 var(--f-mono);font-style:normal;
    clip-path:polygon(10px 0,100% 0,calc(100% - 10px) 100%,0 100%)}
  .bx-tag{position:absolute;left:18px;top:-11px;height:22px;display:flex;align-items:center;padding:0 10px;background:rgba(0,0,0,.85);border:1px solid rgba(255,255,255,.14);
    font:600 10px/1 var(--f-mono);letter-spacing:.16em;color:rgba(255,255,255,.75)}
  .st-box :global(.bx-text){padding:24px 24px 12px;font:clamp(12.5px,1.6cqw,16px)/1.8 var(--f-zh);white-space:pre-wrap;min-height:1.8em}
  .bx-narr :global(.bx-text){font-style:italic;color:rgba(236,238,242,.88)}
  .bx-tools{position:absolute;z-index:3;right:10px;top:6px;display:flex;align-items:center;gap:2px}
  .bx-tools button{height:22px;display:inline-flex;align-items:center;gap:5px;padding:0 6px;color:rgba(236,238,242,.55);font:500 11px/1 var(--f-zh);transition:color .2s,background .2s}
  .bx-tools button:hover:not(:disabled),.bx-tools button[aria-expanded="true"]{color:#fff;background:rgba(255,255,255,.1)}
  .bx-tools button:disabled{opacity:.22}
  .bx-tools button svg{width:16px;height:8px;fill:none;stroke:currentColor;stroke-width:1.4}
  .bx-tools .bx-vo svg{width:12px;height:12px}
  .bx-vo span{max-width:150px;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
  .bx-tools .bx-vo.on{color:#c6d2ff}
  .bx-tools .bx-vo.bad{color:#ffb3bf}
  .bx-vo.on span{font:600 10.5px/1 var(--f-mono)}
  .bx-tools .bx-mo svg{width:12px;height:12px}
  .bx-mo span{max-width:190px;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
  .bx-tools .bx-mo.on{color:#c6d2ff}
  .bx-tools .bx-mo.bad{color:#ffb3bf}
  .bx-mo.on span{font:600 10.5px/1 var(--f-mono)}
  .bx-tools .bx-del:hover{color:#ff9fac}
  .bx-opts{border-top:1px solid rgba(255,255,255,.08);padding:5px 0 9px}
  .op{position:relative;display:grid;grid-template-columns:20px minmax(0,1fr) fit-content(56%) 28px;align-items:center;gap:9px;padding:6px 9px 6px 16px;transition:background .2s}
  .op::before{content:"";position:absolute;left:0;top:6px;bottom:6px;width:2px;background:var(--acc);transform:scaleY(0);transition:transform .25s var(--ease)}
  .op:hover,.op.on{background:rgba(var(--acc-rgb),.14)}
  .op.on{background:rgba(var(--acc-rgb),.22)}
  .op:hover::before,.op.on::before{transform:scaleY(1)}
  :global(.motion) .op{animation:opIn .45s var(--ease) both;animation-delay:calc(var(--i) * 60ms + 140ms)}
  @keyframes opIn{from{opacity:0;transform:translateX(-12px)}}
  .op-n{font:700 12px/1 var(--f-mono);color:#9fb1ff}
  :global(:root[data-skin="crimson"]) .op-n{color:#ff9fac}
  .op :global(.op-t){font:clamp(12px,1.45cqw,15px)/1.6 var(--f-zh);min-width:0}
  .op-c{display:flex;gap:5px;flex-wrap:wrap;justify-content:flex-end;min-width:0}
  .op-k{width:28px;height:28px;display:grid;place-items:center;color:rgba(255,255,255,.62);transition:background .2s,color .2s}
  .op-k:hover{color:#fff;background:rgba(255,255,255,.12)}
  .op-k[aria-expanded="true"]{color:var(--acc-ink);background:var(--acc-fill)}
  .ch{display:inline-flex;align-items:center;gap:5px;height:21px;padding:0 7px;border:1px solid rgba(255,255,255,.14);background:rgba(0,0,0,.4);
    color:rgba(236,238,242,.78);font:500 11px/1 var(--f-ui);white-space:nowrap;max-width:100%;overflow:hidden}
  .ch-act{border-color:rgba(var(--acc-rgb),.75);color:#fff}
  .ch-when{border-style:dashed}
  button.ch-q{cursor:pointer;transition:background .2s}
  button.ch-q:hover{background:rgba(var(--acc-rgb),.32)}
  .ch-bad{border-color:#ff6b81;color:#ffb3bf}
  .ch-go{border-color:rgba(var(--acc-rgb),.85);background:rgba(var(--acc-rgb),.32);color:#fff;font:600 11px/1 var(--f-mono);transition:background .2s}
  button.ch-go:hover{background:var(--acc-fill);color:var(--acc-ink)}
  .ch-end{color:rgba(236,238,242,.5)}
  .ch-end:hover{color:#fff;border-color:rgba(255,255,255,.4)}
  .bx-auto{display:flex;align-items:center;gap:8px;padding:5px 9px 5px 16px;font:500 12px/1.3 var(--f-zh);color:rgba(236,238,242,.72)}
  .bx-auto em{font-style:normal;font-size:11px;color:#ffb3bf;min-width:0;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
  .bx-auto .op-k{flex:none;margin-left:auto}
  .op-adds{display:flex;gap:8px;margin:5px 16px 0}
  .op-add{display:flex;align-items:center;flex:1 1 0;height:28px;padding:0 12px;border:1px dashed rgba(255,255,255,.16);color:rgba(236,238,242,.5);font:12.5px/1 var(--f-zh)}
  .op-add:hover{color:#fff;border-color:rgba(var(--acc-rgb),.75)}
  .op-add.op-auto{flex:none}
  .bx-cont{display:flex;justify-content:flex-end;min-height:11px;padding:0 16px 11px}
  .bx-cont button{display:inline-flex;align-items:center;gap:8px;font:600 11px/1 var(--f-mono);letter-spacing:.14em;color:#fff;padding:6px 8px;opacity:.85}
  .bx-cont button:hover{opacity:1}
  :global(.motion) .bx-cont .chev{animation:nudge 1.2s ease-in-out infinite}
  @keyframes nudge{50%{transform:translateX(3px)}}
  .st-end{position:absolute;z-index:4;inset:0;display:grid;place-content:center;justify-items:center;gap:12px;text-align:center;padding:24px;color:#f3f4f6;
    background:rgba(4,5,9,.8);-webkit-backdrop-filter:blur(4px);backdrop-filter:blur(4px)}
  :global(.motion) .st-end{animation:boxIn .4s var(--ease)}
  .end-k{font:600 9px/1 var(--f-mono);letter-spacing:.32em;color:rgba(255,255,255,.7)}
  .st-end h3{margin:0;font:italic 500 46px/1 var(--f-serif)}
  .st-end h4{margin:0;font:600 17px/1 var(--f-zhs);letter-spacing:.5em}
  .st-end p{margin:0;max-width:34em;color:rgba(255,255,255,.72);font:13px/1.6 var(--f-zh)}
  .end-b{display:flex;gap:18px;margin-top:6px}
  .end-b button{display:inline-flex;align-items:center;gap:8px;height:36px;padding:0 14px;font:600 13px/1 var(--f-zh)}
  .end-b .p1{background:#f3f4f6;color:#16181c}
  .end-b .p1 svg{width:20px;height:10px;fill:none;stroke:currentColor;stroke-width:1.4}
  .end-b .p2{color:#fff;border-bottom:1px solid rgba(255,255,255,.4);height:30px;padding:0 2px}
</style>
