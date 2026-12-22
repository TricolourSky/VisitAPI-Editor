<script>
  import { as } from './assort.svelte.js';
  import { issueText, keyOf } from './rules.js';
  import { t } from './copy.js';

  const keys = $derived(new Set((as.bd.schemes || []).map(keyOf)));
  const iss = $derived((as.bd.issues || []).filter(x => x.questId === as.cur || !keys.has(x.questId)));
  const err = $derived(iss.filter(x => x.level === 'err').length);
</script>

<aside class="as-notes">
  <div class="as-lg">
    <span><i class="k-ll"></i>{t('asLgLL')}</span><span><i class="k-lim"></i>{t('asLgLim')}</span>
    <span><i class="k-box"></i>{t('asLgEmpty')}</span><span>{t('asLgLots')}</span>
  </div>
  <section class="as-chk">
    <div class="as-chh"><b>{t('asInspect')}</b><span class:bad={err}>{t('asIssues', err, iss.length - err)}</span></div>
    {#each iss.slice(0, 8) as x, i (i)}<p class={x.level}>{issueText(t, x)}</p>{:else}<p class="ok">{t('asOK')}</p>{/each}
    {#if iss.length > 8}<p title={iss.slice(8).map(x => issueText(t, x)).join('\n')}>{t('asMore', iss.length - 8)}</p>{/if}
  </section>
  <p class="as-note">{t('asNote')}</p>
</aside>

<style>
  .as-notes{flex:1 1 240px;min-width:240px;max-width:460px;display:grid;gap:22px;padding-top:20px}
  .as-note{margin:0;padding-left:12px;border-left:2px solid var(--line2);font:11.5px/1.8 var(--f-zh);color:var(--fg3)}
  .as-lg{display:flex;flex-wrap:wrap;gap:8px 18px;font:11.5px/1.5 var(--f-zh);color:var(--fg3)}
  .as-lg i{display:inline-block;width:9px;height:9px;margin-right:6px;vertical-align:-1px}
  .as-lg .k-ll{background:var(--acc-fill)}
  .as-lg .k-lim{background:var(--warn);border-radius:50%}
  .as-lg .k-box{box-shadow:0 0 0 2px var(--warn)}
  .as-chk{padding:12px 14px 6px;background:var(--plate);box-shadow:0 0 0 1px var(--line2);outline:1px dashed var(--line3);outline-offset:-5px}
  .as-chh{display:flex;align-items:center;gap:10px;padding-bottom:9px;border-bottom:1px solid var(--line2)}
  .as-chh b{display:flex;align-items:center;gap:7px;font:700 8.5px/1 var(--f-mono);letter-spacing:.24em}
  .as-chh b::before{content:"";width:7px;height:7px;background:var(--acc)}
  .as-chh span{margin-left:auto;font:600 9px/1 var(--f-mono);letter-spacing:.14em;color:var(--fg3)}
  .as-chh span.bad{color:var(--bad)}
  .as-chk p{margin:0;padding:8px 0;border-bottom:1px dashed var(--line);font:12px/1.55 var(--f-zh);color:var(--fg2);overflow-wrap:anywhere}
  .as-chk p:last-child{border-bottom:0}
  .as-chk p.err{color:var(--bad)}
  .as-chk p.warn{color:var(--warn)}
  .as-chk p.ok{color:var(--ok)}
</style>
