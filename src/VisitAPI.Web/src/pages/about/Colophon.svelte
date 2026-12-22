<script>
  import Kick from './Kick.svelte';
  import { SET, rootsOf, qState } from './env.js';
  import { t, REPO } from './copy.js';
  import { post, errText } from '../../lib/api.js';

  let { env } = $props();
  let openErr = $state('');
  const bkN = $derived(env?.bk ? Object.values(env.bk.areas || {}).reduce((n, l) => n + l.length, 0) : null);
  const data = $derived(env ? env.ws.data || env.bk?.data || '' : '');
  const roots = $derived(env ? rootsOf(env) : null);
  const noPack = $derived(!!env && qState(env) === 'nopack');
  const rows = $derived(env ? [
    {k:'mzE_ws', v:roots.ws, set:SET.ws},
    {k:'mzE_q', v:roots.q, set:SET.q, ...(noPack ? {warn:true, note:t('mzNoPackN')} : {})},
    {k:'mzE_m', v:roots.m, set:SET.m},
    {k:'mzE_eft', v:env.q.eft || ''},
    {k:'mzE_build', v:env.ws.build || '', plain:true},
    ...(!data && bkN == null && !env.bkErr ? [] : [bkN == null ? {k:'mzE_data', v:data, note:t('mzDataBad', errText(env.bkErr)), warn:true, open:true}
      : {k:'mzE_data', v:data, note:t('mzDataN', bkN), open:true}])
  ] : []);
  async function openData(){
    try { await post('/api/data/open', {}); openErr = ''; }
    catch (e){ let j = null; try { j = JSON.parse(e.message); } catch {} openErr = j?.why || e.message || String(e); }
  }
</script>

<div class="mz-colo" data-tour={env ? 'i_env' : null}>
  <Kick main={t('mzColo')} />
  <dl>
    {#each rows as r (r.k)}
      <dt>{t(r.k)}</dt>
      <dd>
        {#if !r.plain}<i class:no={!r.v || r.warn}></i>{/if}
        {#if r.v}<code>{#each r.v.split(/(?<=\\)/) as seg}{seg}<wbr />{/each}</code>{#if r.note}<span class:no={r.warn}>{r.note}</span>{/if}{#if r.open}<button type="button" class="op" title={t('mzDataT')} onclick={openData}>{t('mzDataOpen')}</button>{/if}
        {:else if r.set}<button type="button" onclick={r.set}>{t('mzUnset')} · {t('mzSet')} →</button>
        {:else}<span class="no">{r.warn && r.note || t('mzNone')}</span>{/if}
      </dd>
    {/each}
  </dl>
  {#if openErr}<p class="err">{t('mzDataErr', openErr)}</p>{/if}
  <small>{t('mzLive')}</small>
</div>
<div class="mz-au">
  <img src="/ui/author.jpg" alt={t('mzAlt')} width="76" height="76" />
  <b>TricolourSky</b>
  <span>{t('mzRole')}</span>
  <div><a href={REPO} target="_blank" rel="noopener">{t('mzRepo')}</a><a href={REPO + '/issues'} target="_blank" rel="noopener">{t('mzIssueL')}</a></div>
  <small>MIT License · © 2026 TricolourSky</small>
</div>

<style>
  .mz-colo{margin-top:22px;padding-top:12px;border-top:3px double var(--fg)}
  dl{display:grid;grid-template-columns:auto minmax(0,1fr);gap:7px 12px;margin:0;font:12px/1.45 var(--f-zh)}
  dt{color:var(--fg2)}
  dd{margin:0;display:flex;align-items:baseline;gap:8px;min-width:0}
  dd code{min-width:0;font:500 11px/1.45 var(--f-mono);color:var(--fg);overflow-wrap:anywhere}
  dd i{flex:none;width:7px;height:7px;border-radius:50%;background:var(--ok)}
  dd i.no{background:var(--warn)}
  dd span{flex:none;color:var(--fg3)}
  dd .no{color:var(--warn)}
  dd button{font:600 12px/1.45 var(--f-zh);color:var(--warn);border-bottom:1px solid currentColor}
  dd button:hover{color:var(--acc-hi)}
  dd .op{flex:none;color:var(--acc-hi)}
  .err{margin:6px 0 0;font:12px/1.45 var(--f-zh);color:var(--warn)}
  .mz-colo small{display:block;margin-top:8px;font:600 8px/1.4 var(--f-mono);letter-spacing:.2em;color:var(--fg3)}
  .mz-au{display:grid;grid-template-columns:76px 1fr;gap:4px 14px;align-items:center;margin-top:20px;padding-top:14px;border-top:1px solid var(--line2)}
  .mz-au img{grid-row:span 3;width:76px;height:76px;object-fit:cover;filter:grayscale(.15);clip-path:polygon(0 0,100% 0,100% 78%,78% 100%,0 100%)}
  .mz-au b{font:600 18px/1.1 var(--f-serif);letter-spacing:.06em;color:var(--fg)}
  .mz-au span{font:12px/1.5 var(--f-zh);color:var(--fg3)}
  .mz-au div{display:flex;gap:12px;font:600 11.5px/1 var(--f-zh)}
  .mz-au a{color:var(--acc-hi);border-bottom:1px solid currentColor}
  .mz-au small{grid-column:1/-1;margin-top:8px;font:600 8.5px/1 var(--f-mono);letter-spacing:.2em;color:var(--fg3)}
</style>
