<script>
  import { t } from './copy.js';
  let { ready } = $props();
</script>

<div class="ck-sign" data-tour={ready ? 'k_what' : null}>
  <h2>Cloakroom<small>{t('ckSub')}</small></h2>
  <ol class="ck-rules">
    {#each [1, 2, 3, 4] as i}<li><b>{i}</b><span>{t('ckR' + i)}</span></li>{/each}
  </ol>
  <span class="ck-path">{t('ckPath')}</span>
</div>

<style>
  .ck-sign{display:grid;grid-template-columns:auto minmax(0,1fr);gap:22px 34px;align-items:start;padding:18px 22px;background:var(--tag);color:var(--tag-ink);
    box-shadow:8px 8px 0 color-mix(in srgb,var(--acc) 70%,transparent)}
  h2{margin:0;font:italic 400 52px/.9 var(--f-serif);letter-spacing:.01em}
  h2 small{display:block;margin-top:10px;font:600 13px/1 var(--f-zhs);font-style:normal;letter-spacing:.4em;opacity:.85}
  .ck-rules{margin:0;padding:0;list-style:none;display:grid;gap:8px;font:12.5px/1.6 var(--f-zh)}
  li{display:grid;grid-template-columns:24px 1fr;gap:8px}
  li b{font:400 18px/1.1 var(--f-serif);opacity:.7}
  .ck-path{grid-column:1/-1;font:500 10.5px/1.4 var(--f-mono);opacity:.65}
  @media (max-width:860px){.ck-sign{grid-template-columns:minmax(0,1fr)}}
</style>
