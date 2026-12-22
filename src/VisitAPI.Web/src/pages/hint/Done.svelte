<script>
  import QuestSel from './QuestSel.svelte';
  import { hs, need } from './hint.svelte.js';
  import { condOf, findQuest, ownerOf, same } from './rules.js';
  import { condName } from './words.js';
  import { t } from './copy.js';

  let { h } = $props();
  const own = $derived(ownerOf(hs.bd.quests, h.condition)), quest = $derived(own || findQuest(hs.bd.quests, h._q));
  const cond = $derived(condOf(quest, h.condition)), lost = $derived(!!h.condition && !own);
  const pickQ = v => { if (!same(v, own?.id)) h.condition = null; h._q = v; };
  const pickC = e => { const v = e.currentTarget.value; if (v !== '@') h.condition = v.toLowerCase(); };
</script>

<div class="hn-f top"><i>{t('hnQuest')}</i><div><QuestSel word={quest?.id || ''} pick={pickQ} name="dquest" /></div></div>
<div class="hn-f top"><i class:red={need(h, 'cond')}>{t('hnObj')}</i>
  <div>
    <select class="hn-inp" class:bad={need(h, 'cond') || lost} data-f="cond" aria-label={t('hnObj')} disabled={!quest && !lost} onchange={pickC}>
      {#if !cond}<option value="@" selected disabled={!lost}>{lost ? h.condition : t('hnPickObj')}</option>{/if}
      {#each quest?.conds || [] as c}<option value={c.id} selected={c === cond}>{condName(c)}</option>{/each}
    </select>
    {#if lost}<p class="hn-note red" data-miss="cond">{t('hnObjMiss', h.condition)}</p>
    {:else if quest && !quest.conds.length}<p class="hn-note">{t('hnObjNone')}</p>{/if}
  </div>
</div>
<p class="hn-note">{t('hnSaveOnce')}</p>
