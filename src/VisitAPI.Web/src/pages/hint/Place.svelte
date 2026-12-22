<script>
  import Maps from './Maps.svelte';
  import NumBox from './NumBox.svelte';
  import { hs, need } from './hint.svelte.js';
  import { has, orderMaps } from './rules.js';
  import { readF11 } from '../../lib/trig.js';
  import { t } from './copy.js';

  let { h } = $props();
  let off = $state('');
  function paste(v){
    const r = readF11(v);
    if (!r){ off = v.trim() ? 'hnPasteBad' : ''; return; }
    [h.x, h.y, h.z] = [+r.x, +r.y, +r.z];
    const hid = /^hideout$/i.test(r.map);
    off = hid ? 'hnPasteHid' : '';
    if (r.map && !hid && !has(h.maps, r.map)) h.maps = orderMaps(hs.bd.maps, [r.map]);
  }
  const metres = v => /^(?:\d+\.?\d*|\.\d+)$/.test(v) && +v > 0;
</script>

<div class="hn-f top"><i>{t('hnPaste')}</i>
  <div><input class="hn-inp mono" class:bad={off === 'hnPasteBad'} data-f="paste" oninput={e => paste(e.currentTarget.value)} aria-label={t('hnPaste')}
      placeholder="[coord] (120.94, 24.35, -13.06)  location=Sandbox_start" spellcheck="false" />
    <p class="hn-note" class:red={!!off}>{t(off || 'hnPasteD')}</p></div>
</div>
<Maps {h} />
<div class="hn-f"><i class:red={need(h, 'xyz')}>{t('hnXyz')}</i>
  <div class="hn-xyz">{#each ['x', 'y', 'z'] as k (k)}<NumBox value={h[k]} set={v => { h[k] = v; }} bad={need(h, 'xyz') && h[k] == null} ph={k.toUpperCase()} name={k} />{/each}</div>
</div>
<div class="hn-f"><i class:red={need(h, 'radius')}>{t('hnRadius')}</i><NumBox value={h.radius} set={v => { h.radius = v; }} ok={metres} bad={need(h, 'radius')} ph="5" label={t('hnRadius')} name="radius" /></div>

<style>
  .hn-xyz{display:grid;grid-template-columns:repeat(3,minmax(0,1fr));gap:6px}
</style>
