<script>
  import Maps from './Maps.svelte';
  import Place from './Place.svelte';
  import Done from './Done.svelte';
  import Talk from './Talk.svelte';
  import NumBox from './NumBox.svelte';
  import QuestSel from './QuestSel.svelte';
  import States from './States.svelte';
  import { need } from './hint.svelte.js';
  import { KINDS, KIND_EN, setKind } from './rules.js';
  import { ui } from '../../lib/prefs.svelte.js';
  import { t } from './copy.js';

  let { h } = $props();
  const secs = v => /^(?:\d+\.?\d*|\.\d+)$/.test(v);
</script>

<h4 class="hn-h"><i>1</i>{t('hnWhen')}{#if ui.lang === 'zh'}<small>WHEN</small>{/if}</h4>
<div class="hn-kinds" role="group" aria-label={t('hnWhen')}>
  {#each KINDS as k (k)}<button type="button" data-kind={k} aria-pressed={h.kind === k} onclick={() => setKind(h, k)}><b>{t('hk_' + k)}</b><em>{KIND_EN[k]}</em></button>{/each}
</div>
{#if h.kind === 'enter'}
  <Maps {h} />
  <div class="hn-f"><i>{t('hnDelay')}</i><NumBox value={h.delay} set={v => { h.delay = v; }} ok={secs} ph={t('hnDelayPh')} label={t('hnDelay')} name="delay" /></div>
{:else if h.kind === 'place'}
  <Place {h} />
{:else if h.kind === 'quest'}
  <div class="hn-f top"><i class:red={need(h, 'quest')}>{t('hnQuest')}</i><div><QuestSel word={h.quest || ''} pick={v => { h.quest = v; }} bad={need(h, 'quest')} name="quest" /></div></div>
  <div class="hn-f top"><i class:red={need(h, 'qstatus')}>{t('hnStatus')}</i><States list={h.questStatus} set={v => { h.questStatus = v; }} bad={need(h, 'qstatus')} name="qstatus" /></div>
  <p class="hn-note">{t('hnSaveOnce')}</p>
{:else if h.kind === 'done'}
  <Done {h} />
{:else}
  <Talk {h} />
{/if}
{#if h.kind === 'enter' || h.kind === 'place'}
  <div class="hn-once"><button class="hn-tog" type="button" data-act="once" aria-pressed={!!h.once} onclick={() => { h.once = !h.once; }}>{t('hnOnceT')}</button>
    {#if !h.once}<span class="hn-note">{t('hnOnceD')}</span>{/if}</div>
{/if}

<style>
  .hn-kinds{display:grid;grid-template-columns:repeat(5,minmax(0,1fr));box-shadow:inset 0 0 0 1px var(--line3)}
  .hn-kinds button{padding:9px 2px 8px;text-align:center;transition:background .2s,color .2s}
  .hn-kinds button+button{box-shadow:inset 1px 0 0 var(--line2)}
  .hn-kinds b{display:block;font:700 12.5px/1.2 var(--f-zh);color:inherit}
  .hn-kinds em{display:block;margin-top:5px;font:600 7.5px/1 var(--f-mono);font-style:normal;letter-spacing:.14em;color:var(--fg3)}
  .hn-kinds button[aria-pressed="true"]{background:var(--tag);color:var(--tag-ink);box-shadow:none}
  .hn-kinds button[aria-pressed="true"] em{color:color-mix(in srgb,var(--tag-ink) 70%,transparent)}
  .hn-kinds button:not([aria-pressed="true"]):hover{color:var(--acc-hi)}
  .hn-once{display:flex;align-items:center;gap:10px;flex-wrap:wrap;margin-top:12px}
  .hn-once :global(.hn-note){margin:0}
</style>
