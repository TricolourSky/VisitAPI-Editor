<script>
  import { cloth, lookUrl } from './cloth.svelte.js';
  import { pic } from './rules.js';
  import { t } from './copy.js';

  let { id, k, w } = $props();
  const p = $derived(pic(cloth.bd.previews, id, w));
</script>

<span class="fr-art">
  {#if p}<img src={lookUrl(p)} alt="" loading="lazy" title={t('frPicFrom', p)} />
  {:else if k === 'head'}<svg viewBox="0 0 40 48" aria-hidden="true"><ellipse cx="20" cy="18" rx="11" ry="14"/><path d="M14 31v5h12v-5M7 47c2-6 7-9 13-9s11 3 13 9"/></svg>
  {:else if k === 'body'}<svg viewBox="0 0 48 44" aria-hidden="true"><path d="M17 3 8 7 2 20l7 3 3-6v25h24V17l3 6 7-3-6-13-9-4c-1 3-4 5-7 5s-6-2-7-5z"/></svg>
  {:else if k === 'hands'}<svg viewBox="0 0 40 48" aria-hidden="true"><path d="M13 46V27l-5-9c-1-3 2-5 4-3l4 6V8c0-3 4-3 4 0v11V5c0-3 4-3 4 0v14V7c0-3 4-3 4 0v13-8c0-3 4-3 4 0v17c0 8-3 13-7 15v2z"/></svg>
  {:else if k === 'feet'}<svg viewBox="0 0 40 48" aria-hidden="true"><path d="M8 3h24l3 42H24l-4-28-4 28H5z"/></svg>
  {:else}<svg viewBox="0 0 48 32" aria-hidden="true"><path d="M2 16h5l3-9 4 18 4-24 4 30 4-22 4 14 4-8 3 6h9"/></svg>{/if}
</span>

<style>
  .fr-art{display:grid;place-items:center;aspect-ratio:3/2.4;overflow:hidden;background:repeating-linear-gradient(135deg,var(--ink2) 0 6px,var(--plate) 6px 12px);box-shadow:inset 0 0 0 1px var(--line2)}
  .fr-art svg{width:46%;height:70%;fill:none;stroke:var(--fg3);stroke-width:1.5}
  .fr-art img{width:100%;height:100%;object-fit:contain}
</style>
