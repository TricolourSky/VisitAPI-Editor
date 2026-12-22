<script>
  import { build } from '../../lib/build.svelte.js';
  import { hs } from './hint.svelte.js';
  import { t } from './copy.js';

  const rows = $derived.by(() => {
    const r = build.last, out = [];
    if (!hs.bd.isPack) out.push(['warn', '', t('hnNoPack')]);
    for (const s of r?.scripts || []) if (String(s.file).toLowerCase().endsWith('.hints')) for (const e of s.errors || []) out.push(['err', s.file, e.text]);
    for (const m of r?.hintNotes || []) out.push(['warn', '', m]);
    return out;
  });
</script>

<section class="hn-chk" aria-label={t('hnChk')}>
  <div class="hn-chh"><b>{t('hnChk')}</b><span class:bad={rows.some(x => x[0] === 'err')}>{t('hnChkN', rows.length)}</span></div>
  {#each rows as [lv, file, text], i (i)}<p class={lv} data-chk={lv}>{#if file}<code>{file}</code>{/if}{text}</p>
  {:else}<p class={build.last ? 'ok' : ''}>{t(build.last ? 'hnChkOk' : 'hnChkNone')}</p>{/each}
</section>

<style>
  .hn-chk{margin-top:22px;max-width:980px;padding:12px 14px 6px;background:var(--plate);box-shadow:0 0 0 1px var(--line2);outline:1px dashed var(--line3);outline-offset:-5px}
  .hn-chh{display:flex;align-items:center;gap:10px;padding-bottom:9px;border-bottom:1px solid var(--line2)}
  .hn-chh b{display:flex;align-items:center;gap:7px;font:700 8.5px/1 var(--f-mono);letter-spacing:.24em}
  .hn-chh b::before{content:"";width:7px;height:7px;background:var(--acc)}
  .hn-chh span{margin-left:auto;font:600 9px/1 var(--f-mono);letter-spacing:.14em;color:var(--fg3)}
  .hn-chh span.bad{color:var(--bad)}
  p{margin:0;padding:8px 0;border-bottom:1px dashed var(--line);font:12px/1.55 var(--f-zh);color:var(--fg2);overflow-wrap:anywhere}
  p:last-child{border-bottom:0}
  p.err{color:var(--bad)}
  p.warn{color:var(--warn)}
  p.ok{color:var(--ok)}
  code{margin-right:8px;font:600 10.5px/1 var(--f-mono);color:var(--acc-hi)}
</style>
