<script>
  import { Q, touch, dig, del, chapItems, itemLabel } from '../../shared/quest/index.js';
  import { itemsLoad } from '../../shared/items/items.svelte.js';
  import { ui as prefs } from '../../lib/prefs.svelte.js';
  import { t } from './copy.js';

  let { ch, subs } = $props();
  const V = $derived.by(() => { Q.rev; const zh = prefs.lang === 'zh', own = dig(ch, 'visitapi.items') || [];
    return {own:own.map(id => itemLabel(id, zh)), auto:[...new Set(subs.flatMap(chapItems))].filter(x => !own.includes(x)).map(id => itemLabel(id, zh))}; });
  $effect(() => { if (V.own.length || V.auto.length) itemsLoad(); });
  const drop = i => { const L = ch.visitapi.items; L.splice(i, 1); if (!L.length) del(ch, 'visitapi.items'); touch(); };
</script>

<div class="cz-items">
  {#each V.own as n, i}<span class="it"><b>{n}</b><button type="button" data-cdelitem={i} title={t('q_a_del')} aria-label={t('q_a_del')} onclick={() => drop(i)}>✕</button></span>{/each}
  {#each V.auto as n}<span class="it auto" title={t('ch_item_auto')}><b>{n}</b></span>{/each}
  {#if !V.own.length && !V.auto.length}<p class="none">{t('czItemsNone')}</p>{/if}
</div>

<style>
  .cz-items{display:flex;flex-wrap:wrap;align-items:center;gap:6px}
  .it{display:inline-flex;align-items:center;gap:6px;height:28px;padding:0 4px 0 10px;background:var(--plate);box-shadow:inset 0 0 0 1px var(--line3);font:12px/1 var(--f-zh);color:var(--fg)}
  .it b{font-weight:600}
  .it button{width:20px;height:20px;color:var(--fg3)}
  .it button:hover{color:var(--bad)}
  .it.auto{padding-right:10px;background:var(--ink2);box-shadow:none;color:var(--fg3);cursor:help}
  .none{margin:0;padding:10px 12px;outline:1px dashed var(--line3);outline-offset:-1px;font:12px/1.5 var(--f-zh);color:var(--fg3)}
</style>
