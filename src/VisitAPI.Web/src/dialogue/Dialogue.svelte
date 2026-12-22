<script>
  import Stage from './Stage.svelte';
  import Route from './Route.svelte';
  import Sheet from './Sheet.svelte';
  import Source from './Source.svelte';
  import OpenSheet from './OpenSheet.svelte';
  import Drawer from './drawer/Drawer.svelte';
  import DwBack from './drawer/DwBack.svelte';
  import ConvBar from './ConvBar.svelte';
  import ConvText from './ConvText.svelte';
  import ItemPicker from '../shared/items/ItemPicker.svelte';
  import { untrack } from 'svelte';
  import { dlg, saveAll, beatsOf, keepPreview } from '../lib/dialogue.svelte.js';
  import { DW, dwDone } from './drawer/qdraw.svelte.js';
  import { Q } from '../shared/quest/index.js';
  import { PK, plateOf, openCard, esc } from '../shared/pack/pack.svelte.js';
  import { pt } from '../shared/pack/copy.js';
  import { acts } from '../lib/shell.svelte.js';
  import { t } from './copy.js';

  let { hidden } = $props();
  let main, stageW = $state(null), src = $state(false);
  acts.dlg = {
    save:() => saveAll(), dirty:() => dlg.dirty || Q.dirty, plate:'pack',
    badge:() => dlg.doc && {b:dlg.doc.name || '—', i:(dlg.doc.trader || '').slice(0, 8)},
    tools:() => [
      ...(dlg.doc ? [{title:t('view'), icon:'M5.5 4 2 8l3.5 4M10.5 4 14 8l-3.5 4', on:src, run:() => { src = !src; if (src) dwDone(); }}] : []),
      {label:t('open'), title:t('tip_open'), icon:'M1.5 3.5h5l1.5 2h6.5v8h-13z', on:dlg.picking, tour:'open', run:() => { dlg.picking = !dlg.picking; }}]
  };
  /* 4.1.6 预览没有模型、只摆原文时不弹 */
  $effect(() => { if (!hidden && !dlg.doc && !dlg.conv) dlg.picking = true; });
  /* 4.1.6 的预览只能看：模型一被改，整份退回打开时的样子（lib/dialogue.svelte.js keepPreview），只看 conv 和 dirty 两样。
     ⚠️ 必须用 $effect.pre（在界面照改过的样子重画之前退回）：「＋ 新节点」、改名会把舞台换到新节点再换回来，用 $effect 的话舞台上按节点
     重建的那几块（art/Tags.svelte 的大号节点编号）一来一回，绑着的元素被清成 null，之后每次重画都抛错、这次退回也没做 */
  $effect.pre(() => { if (dlg.conv && dlg.dirty) untrack(keepPreview); });
  $effect(() => { if (DW.id) src = false; });

  function grab(e){
    const strap = e.currentTarget, left = main.getBoundingClientRect().left;
    strap.setPointerCapture(e.pointerId); strap.classList.add('drag');
    const move = ev => { stageW = Math.max(520, ev.clientX - left - 6); };
    const up = () => { strap.classList.remove('drag'); strap.removeEventListener('pointermove', move); strap.removeEventListener('pointerup', up); };
    strap.addEventListener('pointermove', move); strap.addEventListener('pointerup', up);
  }
  const nudge = e => { const d = {ArrowLeft:-24, ArrowRight:24}[e.key]; if (d) stageW = Math.max(520, (stageW ?? main.clientWidth * .56) + d); };
  function keys(e){
    if (hidden || !dlg.doc) return;
    const k = e.key, mod = e.ctrlKey || e.metaKey, tag = (e.target.tagName || '').toLowerCase();
    if (mod && k.toLowerCase() === 'f'){ e.preventDefault(); main.querySelector('.find input')?.focus(); return; }
    if (k === 'Escape'){ if (dlg.sheet) dlg.sheet = null; else if (DW.id) dwDone(); else if (src) src = false; else if (dlg.map) dlg.map = false; else dlg.ended = false; return; }
    if (e.target.isContentEditable || tag === 'input' || tag === 'select' || tag === 'textarea' || mod) return;
    const len = beatsOf(dlg.doc.nodes[dlg.cur]).length;
    if (k === 'ArrowRight' && dlg.beat < len - 1) dlg.beat++;
    else if (k === 'ArrowLeft' && dlg.beat > 0) dlg.beat--;
    else if (k === 'm' || k === 'M') dlg.map = !dlg.map;
  }
</script>

<svelte:window onkeydown={keys} />
<main class="main" class:mapmode={dlg.map} class:cv={!!dlg.conv} bind:this={main} {hidden} style:--stage-w={stageW ? stageW + 'px' : null}>
  <!-- 4.1.6 的剧本：顶上横幅；有 5.0 做不到的写法时后台不给模型，下面只摆 4.1.6 原文 -->
  {#if dlg.conv}<ConvBar />{/if}
  {#if dlg.conv && !dlg.conv.rep.ok}
    <ConvText />
  {:else if dlg.doc}
    <Stage />
    <!-- svelte-ignore a11y_no_noninteractive_tabindex, a11y_no_noninteractive_element_interactions -->
    <div class="vstrap" role="separator" aria-orientation="vertical" aria-label="Resize" tabindex="0" onpointerdown={grab} onkeydown={nudge}><i></i></div>
    <Route />
    <!-- rev：4.1.6 预览被改了、整份退回时卡片重建一次—— 卡片里的输入框记着自己最后写的值，不重建的话框里还是改过的字；
         平常的剧本 rev 不变 -->
    {#key dlg.sheet?.kind + ':' + dlg.sheet?.i + ':' + dlg.cur + ':' + dlg.rev}<Sheet />{/key}
    {#if src}<Source close={() => { src = false; }} />{/if}
    <Drawer />
  {:else}
    {@const pk = plateOf('pack')}
    <div class="empty">
      <span class="tag">NO SCRIPT</span><h2>{t('emp_t')}</h2><p>{@html pk.wait ? '&nbsp;' : pk.name && dlg.ws.ok ? t('emp_d', esc(pk.name)) : t('emp_d0')}</p>
      <div class="e-acts">
        <button class="pbtn ink" type="button" onclick={() => { dlg.picking = true; }}>{t('open')}<svg viewBox="0 0 24 12" aria-hidden="true"><path d="M1 6h21M17 1l5 5-5 5"/></svg></button>
        <button class="pbtn e-pk" type="button" data-act="pack" aria-expanded={PK.open === 'pack'} onclick={() => openCard('pack')}><svg viewBox="0 0 16 16" aria-hidden="true"><path d="M2 3.5h4l1.5 2H14v7H2z"/></svg>{pt('pk_title')}</button>
      </div>
    </div>
  {/if}
  {#if dlg.picking}<OpenSheet />{/if}
  <ItemPicker page="dlg" />
</main>
<DwBack />

<style>
  .main{grid-row:2;position:relative;display:grid;grid-template-columns:min(var(--stage-w,56%),calc(100% - 412px)) 12px minmax(0,1fr);
    grid-template-areas:"stage strap route";min-height:0;min-width:0}
  .main.mapmode{grid-template-columns:0 0 minmax(0,1fr)}
  .main.mapmode :global(.stagezone),.main.mapmode .vstrap{display:none}
  /* 4.1.6 的剧本：横幅（ConvBar）占顶上一行，横跨舞台和路线图 */
  .main.cv{grid-template-rows:auto minmax(0,1fr);grid-template-areas:"bar bar bar" "stage strap route"}
  .vstrap{grid-area:strap;position:relative;z-index:4;cursor:col-resize;touch-action:none;
    background:repeating-linear-gradient(0deg,rgba(255,255,255,.035) 0 1px,transparent 1px 3px),var(--strap)}
  .vstrap::before{content:"";position:absolute;inset:0 2px;border:0 dashed rgba(255,255,255,.2);border-width:0 1px}
  .vstrap::after{content:"";position:absolute;inset:0;background:radial-gradient(circle,transparent 2.2px,#c9cfdc 2.4px 3.4px,transparent 3.7px) center 40px/12px 110px repeat-y}
  .vstrap i{position:absolute;z-index:1;left:-6px;right:-6px;top:50%;height:46px;transform:translateY(-50%);border-radius:5px;
    background:linear-gradient(180deg,#2c2f38 0 44%,#141519 44% 56%,#2c2f38 56%);box-shadow:0 0 0 1px #0d0e11,0 6px 14px rgba(0,0,0,.35);transition:background .2s}
  .vstrap i::before{content:"";position:absolute;left:50%;top:7px;width:12px;height:12px;margin-left:-6px;border:1.5px solid #dfe4ee;
    background:linear-gradient(45deg,transparent 45%,#dfe4ee 45% 55%,transparent 55%),linear-gradient(-45deg,transparent 45%,#dfe4ee 45% 55%,transparent 55%)}
  .vstrap i::after{content:"";position:absolute;left:5px;right:5px;bottom:8px;height:4px;border-radius:2px;background:#4a4e5a}
  .vstrap:hover i,.vstrap:global(.drag) i,.vstrap:focus-visible i{background:linear-gradient(180deg,var(--acc) 0 44%,var(--acc-hi) 44% 56%,var(--acc) 56%)}
  .empty{grid-column:1/-1;align-self:center;justify-self:center;display:grid;justify-items:start;gap:14px;max-width:600px;padding:0 24px}
  .empty h2{margin:0;font:600 34px/1.1 var(--f-zhs);letter-spacing:.3em;background:var(--grad);-webkit-background-clip:text;background-clip:text;color:transparent}
  .empty p{margin:0;font:13px/1.8 var(--f-zh);color:var(--fg2)}
  .empty p :global(b){color:var(--navy)}
  .e-acts{display:flex;flex-wrap:wrap;gap:14px}
  .e-pk{gap:8px;background:var(--nametag);box-shadow:inset 0 0 0 1px var(--navy);color:var(--navy);font-weight:700;letter-spacing:.08em}
  .e-pk:hover,.e-pk[aria-expanded="true"]{box-shadow:inset 0 0 0 2px var(--acc);color:var(--acc-hi)}
  .e-pk svg{width:15px;height:15px;fill:none;stroke:currentColor;stroke-width:1.4}
  @media (max-width:860px){
    .main{grid-template-columns:minmax(0,1fr);grid-template-areas:"stage" "route"}
    .main.mapmode{grid-template-areas:"route"}
    .main.cv{grid-template-rows:auto auto auto;grid-template-areas:"bar" "stage" "route"}
    .main.cv.mapmode{grid-template-rows:auto minmax(0,1fr);grid-template-areas:"bar" "route"}
    .vstrap{display:none}
  }
</style>
