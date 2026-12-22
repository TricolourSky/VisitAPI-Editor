<script>
  import { onDestroy } from 'svelte';
  import { dlg, beatsOf } from '../../lib/dialogue.svelte.js';
  import { mediaUrl } from '../../lib/api.js';
  import { voiceOrphan } from '../../lib/dlgedit.js';
  import { t } from '../copy.js';

  let { bgm } = $props();
  let playing = $state(''), audio = null;
  const n = $derived(dlg.doc.nodes[dlg.cur]), b = $derived(beatsOf(n)[dlg.beat]);
  const nar = $derived(b && b.k !== 'npc' ? b.x : null);
  const cur = $derived((bgm ? n.bgm : nar ? nar.audio : n.audio) || '');
  function play(name){
    stop(); if (!name) return;
    audio = new Audio(mediaUrl(name, 'audio')); playing = name;
    audio.onended = () => { playing = ''; };
    audio.play().catch(() => { playing = ''; });
  }
  function stop(){ try { audio?.pause(); } catch (e) {} audio = null; playing = ''; }
  function pick(v){
    if (bgm) n.bgm = v || undefined; else if (nar) nar.audio = v || undefined; else n.audio = v || undefined;
    play(v);
  }
  onDestroy(stop);
</script>

<div class="alist">
  {#each dlg.assets.audio as a (a.name)}
    <div class="arow"><button class="ap" class:on={playing === a.name} type="button" title={t('au_try')} onclick={() => playing === a.name ? stop() : play(a.name)}>{playing === a.name ? '■' : '▶'}</button>
      <button class="an" type="button" aria-pressed={a.name === cur} onclick={() => pick(a.name)}>{a.name}</button></div>
  {/each}
  <div class="arow"><span class="ap"></span><button class="an" type="button" aria-pressed={!cur} onclick={() => pick('')}>{t('au_none')}</button></div>
</div>
{#if !dlg.assets.audio.length}<p class="sh-note">{t('no_audio')}</p>{/if}
{#if cur && !dlg.assets.audio.some(a => a.name === cur)}<p class="say bad">✖ {t('au_missing', cur)}</p>{/if}
{#if !bgm && !nar && voiceOrphan(n)}<p class="say bad">✖ {t('vo_orphan', n.audio)}</p>{/if}
<p class="sh-note">{t(bgm ? 'au_bgm_d' : 'au_vo_d')}</p>

<style>
  .alist{display:grid;gap:4px;margin-top:2px}
  .arow{display:grid;grid-template-columns:32px minmax(0,1fr);gap:4px}
  .ap{height:32px;display:grid;place-items:center;background:var(--paper);box-shadow:0 0 0 1px var(--line2);color:var(--fg2);font:11px/1 var(--f-ui);transition:background .2s,color .2s}
  button.ap:hover{color:var(--acc-hi);box-shadow:0 0 0 1px var(--acc)}
  .ap.on{background:var(--acc-fill);color:var(--acc-ink);box-shadow:none}
  span.ap{background:none;box-shadow:none}
  .an{height:32px;padding:0 10px;text-align:left;background:var(--paper);box-shadow:0 0 0 1px var(--line2);font:500 12px/1 var(--f-mono);color:var(--fg);overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
  .an:hover{box-shadow:0 0 0 1px var(--acc)}
  .an[aria-pressed="true"]{box-shadow:0 0 0 2px var(--acc);color:var(--acc-hi)}
</style>
