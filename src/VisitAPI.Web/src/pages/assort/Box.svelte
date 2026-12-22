<script>
  import Num from './Num.svelte';
  import { as, nameOf } from './assort.svelte.js';
  import { fill, setKid } from './edit.js';
  import { kids } from './rules.js';
  import { t } from './copy.js';

  let { it } = $props();
  const ks = $derived(kids(as.sc, it._id)), slot = $derived(as.box[it._tpl]?.stack?.[0] || null);
</script>

<div class="as-box"><b>{t('asBox')}<small>CONTENTS{slot ? ' · ' + slot.max : ''}</small></b>
  {#each ks as k (k._id)}
    <div class="kid"><span>{nameOf(k._tpl)}</span>
      <Num get={() => k.upd?.StackObjectsCount ?? 1} set={v => setKid(k._id, Number(v), slot?.max)} min={1} max={slot?.max || undefined} label={nameOf(k._tpl)} /></div>
  {:else}
    <div class="box-empty"><b>{t('asEmptyT')}</b><span>{t('asEmptyD')}</span>
      <div><button class="pbtn ink" type="button" data-act="fill" onclick={() => fill(it._id)}>{t('asFill')}</button></div></div>
  {/each}
</div>

<style>
  .as-box{padding:14px 0;border-bottom:1px solid var(--line)}
  .as-box>b{display:flex;align-items:center;gap:8px;margin-bottom:10px;font:600 13px/1 var(--f-zh);color:var(--fg)}
  .as-box>b small{font:600 8px/1 var(--f-mono);letter-spacing:.22em;color:var(--fg3)}
  .kid{display:flex;align-items:center;gap:10px;padding:6px 0;font:12.5px/1.4 var(--f-zh);color:var(--fg)}
  .kid span{flex:1;min-width:0}
  .box-empty{display:grid;gap:6px;padding:10px 12px;background:color-mix(in srgb,var(--warn) 9%,var(--plate));box-shadow:inset 3px 0 0 var(--warn)}
  .box-empty b{font:700 12.5px/1.3 var(--f-zh);color:var(--warn)}
  .box-empty span{font:12px/1.6 var(--f-zh);color:var(--fg2)}
  .box-empty div{margin-top:4px}
</style>
