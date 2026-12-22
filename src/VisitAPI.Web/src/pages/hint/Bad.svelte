<script>
  import { hs, remove } from './hint.svelte.js';
  import { t } from './copy.js';
</script>

<section class="hn-bad" aria-label={t('hnBad')}>
  <div class="hn-bh"><b>{t('hnBad')}</b><span>{hs.bad.length}</span></div>
  <p class="d">{t('hnBadD')}</p>
  {#each hs.bad as r (r.b._k)}
    <div class="hn-bx" data-bad={r.b.line}>
      <pre>{r.b.raw.join('\n')}</pre>
      <p class="why">{r.b.error}</p>
      <div class="at"><span>{t('hnBadAt', r.file, r.b.line)}</span><button type="button" data-act="bad-del" onclick={() => remove(r, t('hnBadAsk'))}>{t('hnBadDel')}</button></div>
    </div>
  {/each}
</section>

<style>
  .hn-bad{margin-top:22px;max-width:980px}
  .hn-bh{display:flex;align-items:center;gap:10px;padding-bottom:9px;border-bottom:1px solid color-mix(in srgb,var(--bad) 55%,transparent)}
  .hn-bh b{display:flex;align-items:center;gap:7px;font:700 12px/1 var(--f-zh);letter-spacing:.14em;color:var(--bad)}
  .hn-bh b::before{content:"";width:7px;height:7px;background:var(--bad)}
  .hn-bh span{margin-left:auto;font:400 22px/1 var(--f-serif);color:var(--bad)}
  .d{margin:8px 0 0;font:11.5px/1.6 var(--f-zh);color:var(--fg3)}
  .hn-bx{margin-top:10px;padding:10px 12px;background:var(--plate);box-shadow:0 0 0 1px var(--line2);border-left:2px solid var(--bad)}
  pre{margin:0;font:500 11.5px/1.6 var(--f-mono);color:var(--fg);white-space:pre-wrap;word-break:break-all}
  .why{margin:6px 0 0;font:12px/1.55 var(--f-zh);color:var(--bad);overflow-wrap:anywhere}
  .at{display:flex;align-items:center;gap:12px;margin-top:8px;font:500 10.5px/1 var(--f-mono);color:var(--fg3)}
  .at button{margin-left:auto;height:26px;padding:0 10px;box-shadow:inset 0 0 0 1px color-mix(in srgb,var(--bad) 55%,transparent);font:600 11.5px/1 var(--f-zh);color:var(--bad)}
  .at button:hover{background:color-mix(in srgb,var(--bad) 10%,transparent)}
</style>
