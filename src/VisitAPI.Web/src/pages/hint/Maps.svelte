<script>
  import { hs, need } from './hint.svelte.js';
  import { S3, allS3, anyS3, has, mapList, orderMaps, toggleMap } from './rules.js';
  import { mapName } from './words.js';
  import { t } from './copy.js';

  let { h } = $props();
  let open = $state(false);
  const known = $derived(hs.bd.maps), list = $derived(mapList(known, h.maps));
  const shown = $derived(list.filter(m => !m.rest || open || has(h.maps, m.id)));
</script>

<div class="hn-f top"><i class:red={need(h, 'maps')}>{t('hnMaps')}</i>
  <div>
    <div class="hn-chips" class:bad={need(h, 'maps')} data-f="maps">
      {#each shown as m (m.id)}
        <button type="button" class:x={!m.known} data-map={m.id} aria-pressed={has(h.maps, m.id)} onclick={() => toggleMap(h, known, m.id)}>{mapName(m.id)}{#if !m.known}<small>{t('hnMapX')}</small>{:else if mapName(m.id) !== m.id}<small>{m.id}</small>{/if}</button>
      {/each}
      <button class="more" type="button" aria-expanded={open} onclick={() => { open = !open; }}>{t('hnMapsMore')}</button>
    </div>
    {#if anyS3(h.maps) && !allS3(h.maps)}<button class="hn-lnk" type="button" data-act="all3" onclick={() => { h.maps = orderMaps(known, [...h.maps, ...S3]); }}>{t('hnAll3')}</button>{/if}
  </div>
</div>
