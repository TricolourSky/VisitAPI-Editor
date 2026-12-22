<script>
  import { hs } from './hint.svelte.js';
  import { findQuest, questName } from './rules.js';
  import { t } from './copy.js';

  let { word, pick, none = '', bad = false, name = '' } = $props();
  let q = $state('');
  const quests = $derived(hs.bd.quests), cur = $derived(findQuest(quests, word)), lost = $derived(!!word && !cur);
  const hit = x => (questName(x) + ' ' + x.name + ' ' + x.id).toLowerCase().includes(q.trim().toLowerCase());
  const list = $derived(quests.filter(x => x === cur || !q.trim() || hit(x)));
  const change = e => { const v = e.currentTarget.value; if (v !== '@') pick(v || null); };
</script>

<div class="hn-qs">
  <select class="hn-inp" class:bad={bad || lost} data-f={name} aria-label={t('hnQuest')} onchange={change}>
    {#if none}<option value="" selected={!word}>{none}</option>{:else if !word}<option value="@" selected disabled>{t('hnPickQ')}</option>{/if}
    {#if lost}<option value="@" selected>{word}</option>{/if}
    {#each list as x}<option value={x.id} selected={x === cur}>{questName(x)}</option>{/each}
  </select>
  {#if quests.length}<input class="hn-inp" bind:value={q} placeholder={t('hnFilter')} aria-label={t('hnFilter')} spellcheck="false" />{/if}
</div>
{#if lost}<p class="hn-note red" data-miss="quest">{t('hnQMiss', word)}</p>{/if}
{#if !quests.length}<p class="hn-note">{t('hnQNone')}</p>{/if}

<style>
  .hn-qs{display:grid;grid-template-columns:minmax(0,1fr) 92px;gap:6px}
</style>
