<script>
  import { dlg, beatsOf } from '../../lib/dialogue.svelte.js';
  import { bgCut, bgOnce, bgWith, bgVid, bgSame, bgIsNone, BG_NONE } from '../../lib/dlgedit.js';
  import { mediaUrl } from '../../lib/api.js';
  import { t } from '../copy.js';

  const n = $derived(dlg.doc.nodes[dlg.cur]), b = $derived(beatsOf(n)[dlg.beat]);
  const nar = $derived(b && b.k !== 'npc' ? b.x : null);
  const eff = $derived((nar && nar.bg) || n.bg || '');
  const own = $derived(nar ? nar.bg || '' : n.bg || '');
  const put = (v, here) => { if (here && nar) nar.bg = v; else n.bg = v; };
  function pick(name){
    if (name ? bgSame(eff, name) : !own) return;
    put(name ? bgWith(name, bgVid(name) && bgOnce(eff)) : '', true);
  }
  const once = () => put(bgWith(bgCut(eff), !bgOnce(eff)), !!own);
</script>

<div class="bgs">
  {#each dlg.assets.bg as a (a.name)}
    <button class="bgt" class:inh={!own && bgSame(eff, a.name)} type="button" aria-pressed={bgSame(eff, a.name)} onclick={() => pick(a.name)}>
      {#if a.video}<i class="vid"><video src={mediaUrl(a.name)} muted preload="metadata"></video></i><em>MP4</em>{:else}<i style:background-image="url({mediaUrl(a.name)})"></i>{/if}
      <span>{a.name}</span></button>
  {/each}
  <button class="bgt none" class:inh={!own && bgIsNone(eff)} type="button" aria-pressed={bgIsNone(eff)} onclick={() => pick(BG_NONE)}><i>{t('bgNone')}</i><span>{BG_NONE}</span></button>
  <button class="bgt none" type="button" aria-pressed={!own} onclick={() => pick('')}><i>{t('bgUnset')}</i><span>—</span></button>
</div>
{#if !dlg.assets.bg.length}<p class="say bad">✖ {!dlg.ws.ok ? t('why_nows') : !dlg.ws.hasBg ? t('why_nobg') : t('why_nofile')}</p>{/if}
{#if bgVid(eff)}
  <h4 class="sh-h4">{t('bgPlay')}</h4>
  <div class="sw2"><button type="button" aria-pressed={bgOnce(eff)} onclick={once}>{t('bgOnce')}</button></div>
  <p class="sh-note">{t('bgOnceD')}</p>
{:else if bgOnce(eff)}<p class="sh-note">{t('bgOnceImg')}</p>{/if}
{#if eff}<p class="sh-note mono">bg: {eff}</p>{/if}
{#if bgIsNone(eff)}<p class="sh-note">{t('bgNoneD')}</p>
{:else if !own}<p class="sh-note">{t(nar ? 'bgUnsetBeat' : 'bgUnsetNode')}</p>{/if}
<p class="sh-note">{t(nar ? 'bgOwnBeat' : 'bgOwnNode')}</p>

<style>
  .bgs{display:grid;grid-template-columns:1fr 1fr;gap:8px}
  .bgt{position:relative;display:grid;gap:5px;padding:4px;text-align:left;background:var(--paper);box-shadow:0 0 0 1px var(--line2)}
  .bgt:hover{box-shadow:0 0 0 1px var(--line3)}
  .bgt[aria-pressed="true"]{box-shadow:0 0 0 2px var(--acc)}
  .bgt.inh[aria-pressed="true"]{box-shadow:0 0 0 1px var(--line2);outline:2px dashed var(--acc);outline-offset:-1px}
  .bgt i{display:block;aspect-ratio:16/9;overflow:hidden;background:#04050a center/cover no-repeat}
  .bgt i video{width:100%;height:100%;object-fit:cover}
  .bgt.none i{display:grid;place-items:center;background:var(--ink2);color:var(--fg3);font:12px/1 var(--f-zh);font-style:normal}
  .bgt span{font:500 10.5px/1.2 var(--f-mono);color:var(--fg2);white-space:nowrap;overflow:hidden;text-overflow:ellipsis}
  .bgt em{position:absolute;left:8px;top:8px;padding:2px 5px;background:rgba(0,0,0,.65);color:#fff;font:700 8.5px/1 var(--f-mono);font-style:normal;letter-spacing:.1em}
  .mono{font-family:var(--f-mono);word-break:break-all}
</style>
