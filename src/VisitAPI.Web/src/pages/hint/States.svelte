<script>
  import { hs } from './hint.svelte.js';
  import { MAIN_ST, toggleSt } from './rules.js';
  import { stName } from './words.js';
  import { t } from './copy.js';

  let { list, set, bad = false, keep1 = false, name = '' } = $props();
  let open = $state(false);
  const all = $derived(hs.bd.statuses), shown = $derived(all.filter((s, i) => i < MAIN_ST || open || list.includes(s)));
  const tog = s => { const v = toggleSt(list, all, s); if (!keep1 || v.length) set(v); };
</script>

<div class="hn-chips" class:bad data-f={name}>
  {#each shown as s (s)}<button type="button" data-st={s} aria-pressed={list.includes(s)} onclick={() => tog(s)}>{stName(all, s)}{#if stName(all, s) !== s}<small>{s}</small>{/if}</button>{/each}
  <button class="more" type="button" aria-expanded={open} onclick={() => { open = !open; }}>{t('hnMore')}</button>
</div>
