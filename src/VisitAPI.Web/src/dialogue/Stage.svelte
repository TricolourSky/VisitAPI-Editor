<script>
  import StageTitle from './StageTitle.svelte';
  import StageBox from './StageBox.svelte';
  import Drift from './art/Drift.svelte';
  import Charms from './art/Charms.svelte';
  import Tags from './art/Tags.svelte';
  import Strap from './art/Strap.svelte';
  import { dlg, select, beatsOf, toggleSheet, sheetOn } from '../lib/dialogue.svelte.js';
  import { isReserved } from '../lib/dlg.js';
  import { entryTag } from '../lib/route.js';
  import { bgCut, bgOnce, bgVid, bgIsNone, addNarr, trBags, docLangs } from '../lib/dlgedit.js';
  import { mediaUrl } from '../lib/api.js';
  import { t } from './copy.js';

  const doc = $derived(dlg.doc), R = $derived(dlg.R), n = $derived(doc.nodes[dlg.cur]);
  const ents = $derived(R.entry.filter(e => e.node === dlg.cur));
  const beats = $derived(beatsOf(n)), beat = $derived(Math.min(dlg.beat, beats.length - 1)), it = $derived(beats[beat]);
  const voice = b => b.k === 'npc' ? n.audio : b.x.audio;
  const label = b => b.k === 'npc' ? t('beatNpc') : t(b.k === 'narr' ? 'beatNarr' : 'beatPost', b.i + 1);
  const outs = $derived(n.opts.map(o => o.to).filter(Boolean).concat(n.jump ? [n.jump] : []));
  const bg = $derived((it.k !== 'npc' && it.x.bg) || n.bg || '');
  const asset = $derived(bg ? dlg.assets.bg.find(a => a.name.toLowerCase() === bgCut(bg).toLowerCase()) : null);
  const isEntry = id => R.entry.some(e => e.node === id);
  const hasQuest = id => doc.nodes[id].opts.some(o => o.act);
  const bags = $derived(trBags(doc)), langs = $derived(docLangs(doc, dlg.added));
  const done = l => bags.filter(([k, h]) => h[k]?.[l]).length;
  const add = before => { dlg.beat = addNarr(n, before); };
</script>

<section class="stagezone">
  <Drift />
  <StageTitle />
  <div class="st-area">
    <Strap />
    <Tags />
    <div class="ruler">
      {#each doc.order as id (id)}
        <button type="button" class:e={isEntry(id)} class:q={hasQuest(id)} class:on={id === dlg.cur} title="<{id}>" aria-label={id}
          data-l={isEntry(id) || id === dlg.cur ? id : undefined} onclick={() => select(id)}><i class="xs"></i></button>
      {/each}
    </div>
    <div class="plate">
      <div class="pl-hd"><span class="k">{dlg.tl ? 'PREVIEW · ' + dlg.tl.toUpperCase() : 'PREVIEW'}</span>
        <div class="pl-beats">
          <button class="bt-nav" type="button" aria-label={t('prev')} disabled={beat <= 0} onclick={() => { dlg.beat = beat - 1; }}><svg viewBox="0 0 24 12" aria-hidden="true"><path d="M23 6H2M7 1L2 6l5 5"/></svg></button>
          <button class="bt-add" type="button" title={t('addNarrT')} onclick={() => add(true)}>＋ {t('addNarr')}</button>
          <div class="bts">{#each beats as b, i}<button class="bt" class:on={i === beat} class:vo={voice(b)} type="button" title={voice(b) ? '♪ ' + voice(b) : undefined} onclick={() => { dlg.beat = i; }}>{label(b)}</button>{/each}</div>
          <button class="bt-add" type="button" title={t('addPostT')} disabled={!n.npc} onclick={() => add(false)}>＋ {t('addPost')}</button>
          <button class="bt-nav" type="button" aria-label={t('next')} disabled={beat >= beats.length - 1} onclick={() => { dlg.beat = beat + 1; }}><svg viewBox="0 0 24 12" aria-hidden="true"><path d="M1 6h21M17 1l5 5-5 5"/></svg></button>
          <span class="bt-meta">{t('optsN', n.opts.length)}{#if outs.length}{' · ' + t('to') + ' '}{#each outs as x}<b>{isReserved(x) ? t('rsv_' + x.slice(1)) : x}</b>{/each}{/if}</span>
        </div>
        <div class="pl-langs">
          <button class="lt" type="button" aria-pressed={!dlg.tl} title={t('lt_def_d')} onclick={() => { dlg.tl = ''; }}>{t('lt_def')}</button>
          {#each langs as l}<button class="lt" class:bad={l === 'ch'} type="button" aria-pressed={dlg.tl === l} title={l === 'ch' ? t('lt_ch_drop') : t('lt_stat', done(l), bags.length)} onclick={() => { dlg.tl = l; }}>{l.toUpperCase()}<i>{done(l)}/{bags.length}</i></button>{/each}
          <button class="lt add" type="button" title={t('lt_add_d')} data-sheet="lang:-1" aria-expanded={sheetOn('lang')} onclick={() => toggleSheet('lang')}>{t('lt_add')}</button>
        </div>
      </div>
      <div class="fwrap"><div class="frame">
        {#key asset?.name}
          {#if asset?.video}<video class="st-bg" src={mediaUrl(asset.name)} autoplay muted playsinline loop={!bgOnce(bg)}></video>
          {:else if asset}<div class="st-bg" style:background-image="url({mediaUrl(asset.name)})"></div>{/if}
        {/key}
        {#if bgIsNone(bg)}<div class="bg-clear"><span>{t('bgNoneStage')}</span></div>
        {:else if bg && !asset}<div class="bg-miss">{t('bgMiss', bgCut(bg))}</div>{/if}
        <button class="bg-pick" type="button" aria-label={t('bgHint')} data-sheet="bg:-1" aria-expanded={sheetOn('bg')} onclick={() => toggleSheet('bg')}></button>
        <div class="st-shade"></div>
        <div class="st-hud">
          {#if dlg.tl}<span class="hud-lang">{dlg.tl.toUpperCase()}</span>{/if}
          {#each ents as e}<span class="hud-e">{entryTag(e)}</span>{/each}
          {#if asset?.video || bgVid(bg)}<span class="hud-mp4">{bgOnce(bg) ? 'MP4 · ' + t('bgOnce') : 'MP4 LOOP'}</span>{/if}
          <button class="hud-bgm" class:on={n.bgm} type="button" title={t('au_bgm_tip')} data-sheet="audio:0" aria-expanded={sheetOn('audio', 0)} onclick={() => toggleSheet('audio', 0)}>♪ {n.bgm || 'BGM'}</button>
        </div>
        <span class="bg-hint" class:on={sheetOn('bg')}>{t('bgHint')}<i>{bgIsNone(bg) ? t('bgNone') : bg ? bgCut(bg) : '—'}</i></span>
        <StageBox {n} {beats} {beat} />
      </div></div>
    </div>
  </div>
  <Charms />
</section>

<style>
  .stagezone{grid-area:stage;position:relative;display:flex;flex-direction:column;min-height:0;min-width:0;overflow:hidden;container:stz/inline-size}
  .st-area{position:relative;flex:1;min-height:0;container-type:size;display:flex;align-items:center;justify-content:center;overflow:hidden}
  .ruler{position:absolute;left:20px;top:10%;bottom:10%;width:24px;z-index:1;display:flex;flex-direction:column}
  .ruler::after{content:"";position:absolute;left:4px;top:0;bottom:0;width:1px;background:var(--line);z-index:-1}
  .ruler button{position:relative;flex:1 1 0;min-height:3px;color:var(--stitch)}
  .ruler .xs{position:absolute;left:0;top:50%;width:9px;height:9px;margin-top:-4.5px;transition:transform .25s var(--ease)}
  .ruler button.e{color:var(--navy)}
  .ruler button.q{color:var(--slate)}
  .ruler button.on{color:var(--acc)}
  .ruler button.on .xs{transform:scale(1.6)}
  .ruler button:hover{color:var(--navy)}
  .ruler button:hover .xs{transform:scale(1.35)}
  .ruler button[data-l]::after{content:attr(data-l);position:absolute;left:28px;top:50%;translate:0 -50%;max-width:34px;overflow:hidden;text-overflow:ellipsis;
    font:600 8.5px/1 var(--f-mono);letter-spacing:.04em;color:var(--fg3);white-space:nowrap}
  .ruler button.on::after{color:var(--acc-hi)}
  .plate{position:relative;z-index:2;width:min(calc(100cqw - 180px),calc((100cqh - 75px) * 16 / 9 + 20px));background:var(--plate);
    box-shadow:0 0 0 1px var(--line),0 30px 80px var(--sh);outline:1.5px dashed rgba(var(--acc-rgb),.36);outline-offset:8px}
  .pl-hd{display:flex;align-items:center;gap:12px;height:34px;padding-right:12px;background:var(--tag);color:var(--tag-ink);white-space:nowrap;overflow:hidden}
  .pl-hd .k{flex:none;align-self:stretch;display:flex;align-items:center;padding:0 10px;background:var(--acc-fill);color:var(--acc-ink);font:700 8.5px/1 var(--f-mono);letter-spacing:.22em}
  .pl-beats{flex:1;display:flex;align-items:center;gap:6px;min-width:0;height:100%}
  .bt-nav{flex:none;width:28px;height:26px;display:grid;place-items:center;color:inherit;opacity:.7}
  .bt-nav:hover:not(:disabled){opacity:1}
  .bt-nav:disabled{opacity:.25}
  .bt-nav svg{width:20px;height:10px;fill:none;stroke:currentColor;stroke-width:1.4}
  .bts{display:flex;min-width:0;overflow-x:auto;scrollbar-width:none}
  .bt{position:relative;flex:none;height:26px;padding:0 10px;font:600 12px/1 var(--f-zh);color:inherit;opacity:.55}
  .bt+.bt{border-left:1px solid color-mix(in srgb,currentColor 22%,transparent)}
  .bt:hover{opacity:.9}
  .bt.on{opacity:1}
  .bt.on::after{content:"";position:absolute;left:8px;right:8px;bottom:1px;height:2px;background:var(--acc)}
  .bt.vo::before{content:"♪";margin-right:4px;font-size:10px;opacity:.85}
  .bt-add{flex:none;height:22px;padding:0 7px;border:1px dashed color-mix(in srgb,currentColor 40%,transparent);font:600 11.5px/1 var(--f-zh);color:inherit;opacity:.7;transition:opacity .2s,border-color .2s}
  .bt-add:hover:not(:disabled){opacity:1;border-color:var(--acc)}
  .bt-add:disabled{opacity:.3}
  .bt-meta{flex:1 1 0;text-align:right;font:500 11px/1.3 var(--f-zh);opacity:.65;white-space:nowrap;overflow:hidden;text-overflow:ellipsis;min-width:0}
  .bt-meta b{font:600 11px/1 var(--f-mono)}
  .bt-meta b+b{margin-left:.5em}
  .pl-langs{flex:none;display:flex;align-items:center;gap:3px}
  .lt{height:22px;display:inline-flex;align-items:center;gap:5px;padding:0 7px;color:inherit;opacity:.62;box-shadow:inset 0 0 0 1px color-mix(in srgb,currentColor 28%,transparent);
    font:700 10.5px/1 var(--f-mono);letter-spacing:.06em;transition:opacity .2s}
  .lt:first-child{font:600 11.5px/1 var(--f-zh);letter-spacing:.04em}
  .lt i{font-style:normal;font-weight:500;font-size:9.5px;opacity:.75}
  .lt:hover{opacity:.95}
  .lt[aria-pressed="true"]{opacity:1;background:var(--acc-fill);color:var(--acc-ink);box-shadow:none}
  .lt.add{box-shadow:none;border:1px dashed color-mix(in srgb,currentColor 42%,transparent);font:600 11px/1 var(--f-zh);letter-spacing:0}
  .lt.add:hover,.lt.add[aria-expanded="true"]{opacity:1;border-color:var(--acc)}
  .lt.bad:not([aria-pressed="true"]){color:var(--bad);opacity:.9}
  @container stz (max-width:1020px){.bt-meta{display:none}}
  .fwrap{position:relative;margin:10px;aspect-ratio:16/9}
  .fwrap::after{content:"";position:absolute;inset:-4px;pointer-events:none;z-index:5;--h:var(--acc);
    background:linear-gradient(var(--h),var(--h)) left top/7px 7px no-repeat,linear-gradient(var(--h),var(--h)) right top/7px 7px no-repeat,
    linear-gradient(var(--h),var(--h)) left bottom/7px 7px no-repeat,linear-gradient(var(--h),var(--h)) right bottom/7px 7px no-repeat}
  .frame{position:absolute;inset:0;overflow:hidden;background:#04050a;container-type:inline-size}
  .st-bg{position:absolute;inset:0;width:100%;height:100%;object-fit:cover;background:center/cover no-repeat;transform:scale(1.03)}
  :global(.motion) .st-bg{animation:bgIn .8s var(--ease) both,kb 26s ease-in-out .8s infinite alternate}
  @keyframes bgIn{from{opacity:0}}
  @keyframes kb{from{transform:scale(1.03)}to{transform:scale(1.1)}}
  .bg-miss{position:absolute;left:14px;right:14px;top:44%;text-align:center;font:500 12px/1.5 var(--f-zh);color:rgba(255,255,255,.55)}
  .bg-clear{position:absolute;inset:0;display:grid;place-items:center;background:repeating-conic-gradient(rgba(255,255,255,.07) 0 25%,transparent 0 50%) 0 0/28px 28px}
  .bg-clear span{padding:4px 10px;background:rgba(0,0,0,.55);font:500 12px/1.5 var(--f-zh);color:rgba(255,255,255,.7)}
  .bg-pick{position:absolute;inset:0;z-index:1;cursor:pointer}
  .st-shade{position:absolute;inset:0;z-index:1;pointer-events:none;background:linear-gradient(180deg,rgba(0,0,0,.42),transparent 22%,transparent 44%,rgba(0,0,0,.76))}
  .st-hud{position:absolute;z-index:2;left:14px;top:12px;right:14px;display:flex;flex-wrap:wrap;gap:7px;align-items:center;font:500 10.5px/1 var(--f-mono);color:rgba(255,255,255,.75);pointer-events:none}
  .st-hud button{pointer-events:auto}
  .hud-lang{display:inline-flex;align-items:center;height:20px;padding:0 8px;background:var(--acc-fill);color:var(--acc-ink);font:700 9.5px/1 var(--f-mono);letter-spacing:.16em}
  .hud-e{padding:5px 7px;background:var(--acc-fill);color:var(--acc-ink);font:700 9px/1 var(--f-mono);letter-spacing:.12em}
  .hud-mp4{padding:4px 6px;border:1px solid rgba(255,255,255,.45);font:700 9px/1 var(--f-mono);letter-spacing:.12em}
  .hud-bgm{display:inline-flex;align-items:center;height:20px;padding:0 8px;background:rgba(0,0,0,.5);color:rgba(255,255,255,.62);box-shadow:inset 0 0 0 1px rgba(255,255,255,.2);
    font:600 10px/1 var(--f-mono);letter-spacing:.06em;transition:color .2s,background .2s}
  .hud-bgm:hover,.hud-bgm[aria-expanded="true"]{color:#fff;background:rgba(0,0,0,.72)}
  .hud-bgm.on{color:#fff;background:rgba(var(--acc-rgb),.42);box-shadow:inset 0 0 0 1px rgba(var(--acc-rgb),.9)}
  .bg-hint{position:absolute;z-index:3;right:14px;top:12px;display:flex;align-items:center;gap:8px;height:24px;padding:0 9px;background:rgba(0,0,0,.6);color:#fff;
    font:600 11px/1 var(--f-zh);opacity:0;transform:translateY(-4px);transition:opacity .2s,transform .2s;pointer-events:none}
  .bg-hint i{font:500 10px/1 var(--f-mono);font-style:normal;opacity:.7}
  .frame:hover:not(:has(:global(.st-box:hover),:global(.st-end:hover))) .bg-hint,.bg-hint.on{opacity:1;transform:none}
  .stagezone :global(.chm){position:absolute;width:0;height:0;transform-origin:0 0}
  :global(.motion) .stagezone :global(.chm){animation:chSway var(--sw,4.6s) ease-in-out var(--sd,0s) infinite alternate}
  @keyframes chSway{from{rotate:calc(var(--sa,3.5deg) * -1)}to{rotate:var(--sa,3.5deg)}}
  .stagezone :global(.chj){position:absolute;left:0;top:0;transform-origin:0 0}
  :global(.motion) .stagezone :global(.chj.jolt){animation:chJolt 1.7s cubic-bezier(.3,.7,.4,1)}
  @keyframes chJolt{14%{rotate:10deg}34%{rotate:-6.5deg}54%{rotate:3.6deg}74%{rotate:-1.6deg}}
  .stagezone :global(.chn){position:absolute;left:-1.5px;top:0;width:3px;height:var(--L);background:radial-gradient(circle,#b4bccd 1.1px,transparent 1.5px) 50% 0/3px 4px repeat-y}
  .stagezone :global(.chs){position:absolute;left:calc(var(--cw) / -2);top:var(--L);overflow:visible;filter:drop-shadow(0 4px 5px rgba(20,28,60,.22))}
  .stagezone :global(.glt){position:absolute;width:13px;height:13px;margin:-6.5px 0 0 -6.5px;opacity:0;pointer-events:none;background:radial-gradient(circle,#fff 28%,var(--stitch) 72%);
    clip-path:polygon(50% 0,58% 42%,100% 50%,58% 58%,50% 100%,42% 58%,0 50%,42% 42%)}
  :global(.motion) .stagezone :global(.glt){animation:twk var(--tw,9s) ease-in-out var(--td,0s) infinite}
  @keyframes twk{0%,84%,100%{opacity:0;transform:scale(.2)}91%{opacity:1;transform:scale(1) rotate(45deg)}}
  .stagezone :global(:is(.chs,.bstrap) .rg){fill:none;stroke:#c3cad8;stroke-width:1.5}
  .stagezone :global(:is(.chs,.bstrap) .tb){fill:var(--strap)}
  .stagezone :global(:is(.chs,.bstrap) .b1){fill:#2c2f38;stroke:#0d0e11;stroke-width:1}
  .stagezone :global(:is(.chs,.bstrap) .b2){fill:#141519}
  .stagezone :global(:is(.chs,.bstrap) .bx){fill:none;stroke:#dfe4ee;stroke-width:1.3}
  .stagezone :global(:is(.chs,.bstrap) .b3){fill:#4a4e5a}
  .stagezone :global(:is(.chs,.bstrap) .xs0){fill:none;stroke:#c3cad8;stroke-width:11;stroke-linecap:round}
  .stagezone :global(:is(.chs,.bstrap) .xs1){fill:none;stroke:var(--acc);stroke-width:7.4;stroke-linecap:round}
  .stagezone :global(:is(.chs,.bstrap) .xs2){fill:none;stroke:#fff;stroke-width:1.6;stroke-linecap:round;opacity:.7}
  .stagezone :global(:is(.chs,.bstrap) .tg){fill:#fbfcff;stroke:var(--navy);stroke-width:1.2}
  .stagezone :global(:is(.chs,.bstrap) .te){fill:none;stroke:var(--navy);stroke-width:1.1}
  .stagezone :global(:is(.chs,.bstrap) .tv){fill:none;stroke:var(--acc);stroke-width:2.2}
  .stagezone :global(:is(.chs,.bstrap) .tc){fill:none;stroke:var(--peri);stroke-width:1.1}
  .stagezone :global(:is(.chs,.bstrap) .pk0){fill:#fbfcff;stroke:var(--line3);stroke-width:1}
  .stagezone :global(:is(.chs,.bstrap) .pk1){fill:var(--navy)}
  .stagezone :global(:is(.chs,.bstrap) .pk2){fill:none;stroke:var(--peri);stroke-width:1;stroke-dasharray:2 2}
  .stagezone :global(.bstrap svg:first-child){position:absolute;left:0;top:0;overflow:visible;filter:drop-shadow(0 5px 7px rgba(20,28,60,.2))}
  .stagezone :global(.bstrap .wb){fill:var(--strap)}
  .stagezone :global(.bstrap .st){fill:none;stroke:rgba(255,255,255,.24);stroke-width:1;stroke-dasharray:4 3}
  .stagezone :global(.bstrap .ey){fill:#3a3d48;stroke:#c9cfdc;stroke-width:1.6}
  .stagezone :global(.bstrap .b4){fill:#23252d;stroke:#0d0e11;stroke-width:1}
  .stagezone :global(.bstrap .b5){fill:none;stroke:#4a4e5a;stroke-width:1.6}
  .stagezone :global(.bstrap .xs0){stroke-width:7}
  .stagezone :global(.bstrap .xs1){stroke-width:4.6}
  .stagezone :global(.bstrap .dr){fill:none;stroke:#c3cad8;stroke-width:2}
  .stagezone :global(.bstrap .sh){position:absolute;top:8px;height:14px;overflow:hidden}
  .stagezone :global(.bstrap .sh i){position:absolute;top:0;bottom:0;left:0;width:120px;background:linear-gradient(90deg,transparent,rgba(255,255,255,.22),transparent);opacity:0}
  :global(.motion) .stagezone :global(.bstrap .sh i){animation:sheen 13s ease-in-out 4s infinite}
  @keyframes sheen{0%{transform:translateX(-130px);opacity:0}5%{opacity:1}38%,100%{transform:translateX(var(--sx));opacity:0}}
  .plate :global(.sewrun){position:absolute;left:-8px;right:-8px;top:-9.5px;height:2px;pointer-events:none}
  .plate :global(.sewrun i){position:absolute;inset:0;background:repeating-linear-gradient(90deg,var(--acc) 0 5px,transparent 5px 8px);animation:sewLine 3.6s var(--ease-io) forwards}
  .plate :global(.sewrun svg){position:absolute;left:0;top:-11px;width:26px;height:14px;margin-left:-24px;overflow:visible;animation:sewNdl 3.6s var(--ease-io) forwards}
  .plate :global(.sewrun .nb){stroke:var(--navy);stroke-width:2;stroke-linecap:round}
  @keyframes sewLine{0%{clip-path:inset(0 100% 0 0)}65%{clip-path:inset(0 0 0 0);opacity:1}100%{clip-path:inset(0 0 0 0);opacity:0}}
  @keyframes sewNdl{0%{left:0;opacity:0}8%{opacity:1}65%{left:100%;opacity:1}80%,100%{left:100%;opacity:0}}
  @media (max-width:860px){
    .st-area{container-type:inline-size;padding:14px 12px}
    .ruler{display:none}
    .plate{width:100%}
    .stagezone :global(.charms),.stagezone :global(.st-ax),.stagezone :global(.bstrap){display:none}
  }
</style>
