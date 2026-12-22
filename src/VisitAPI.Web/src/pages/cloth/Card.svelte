<script>
  import Art from './Art.svelte';
  import { cloth, put, putAll } from './cloth.svelte.js';
  import { ref, wname } from './rules.js';
  import { ui } from '../../lib/prefs.svelte.js';
  import { t } from './copy.js';

  let { w } = $props();
  const k = $derived(cloth.tab), id = $derived(w.parts[k] || '');
  const on = $derived(ref(cloth.file, cloth.wear, k) === w.key);
  const ks = $derived(Object.keys(w.parts)), many = $derived(ks.length > 1);
  const allOn = $derived(many && ks.every(x => ref(cloth.file, cloth.wear, x) === w.key));
  const name = $derived(wname(w, ui.lang)), other = $derived(ui.lang === 'zh' ? w.en : w.zh);
</script>

<div class="fr-cw" class:many>
  <button class="fr-card" class:on type="button" data-key={w.key} title={on ? t('frOnlyOn') : t('frOnly', t('frP_' + k))} onclick={() => put(k, w.key)}>
    {#if on}<em>{t('frInUse')}</em>{/if}
    <Art {id} {k} {w} />
    <b>{name}</b>{#if other && other !== name}<small>{other}</small>{/if}
    <code title={id}>{id.length > 14 ? id.slice(0, 6) + '…' + id.slice(-4) : id}</code>
  </button>
  {#if many}<button class="fr-set" class:on={allOn} type="button" title={t('frSetHint', ks.map(x => t('frP_' + x)).join(' + '))} onclick={() => putAll(w.key)}>{t(allOn ? 'frSetOn' : 'frSet')}</button>{/if}
</div>

<style>
  .fr-cw{position:relative;display:grid;transition:transform .25s var(--ease)}
  .fr-cw:hover{transform:translateY(-2px)}
  .fr-card{position:relative;display:grid;gap:8px;align-content:start;padding:22px 12px 12px;background:var(--plate);text-align:left;box-shadow:0 0 0 1px var(--line2),0 10px 22px var(--sh);transition:box-shadow .2s}
  .fr-cw.many .fr-card{padding-bottom:46px}
  .fr-card:hover{box-shadow:0 0 0 1px var(--acc),0 12px 26px var(--sh)}
  .fr-card::before{content:"";position:absolute;left:12px;top:8px;width:9px;height:9px;border-radius:50%;box-shadow:inset 0 0 0 2px var(--fg3),0 0 0 2px var(--plate)}
  .fr-card b{font:600 13px/1.3 var(--f-zh);color:var(--fg);overflow-wrap:anywhere}
  .fr-card small{font:italic 400 12px/1.1 var(--f-serif);color:var(--fg3);overflow-wrap:anywhere}
  .fr-card code{font:500 10px/1 var(--f-mono);color:var(--fg3)}
  .fr-card em{position:absolute;right:10px;top:7px;padding:3px 6px;background:var(--acc);font:700 8px/1 var(--f-mono);font-style:normal;letter-spacing:.16em;color:var(--acc-ink)}
  .fr-card.on{box-shadow:0 0 0 2px var(--acc),0 12px 26px var(--sh)}
  .fr-set{position:absolute;left:12px;bottom:12px;height:26px;padding:0 9px;box-shadow:inset 0 0 0 1px var(--acc);font:700 11px/1 var(--f-zh);color:var(--acc-hi);transition:background .2s,color .2s}
  .fr-set:hover,.fr-set.on{background:var(--acc);color:var(--acc-ink)}
</style>
