<script>
  import Story from './Story.svelte';
  import Toc from './Toc.svelte';
  import Notes from './Notes.svelte';
  import Colophon from './Colophon.svelte';
  import { acts } from '../../lib/shell.svelte.js';
  import { PAGES } from '../../lib/pages.js';
  import { readEnv, qState } from './env.js';
  import { t } from './copy.js';

  let { hidden } = $props();
  let env = $state(null);
  $effect(() => { if (!hidden) readEnv().then(e => { env = e; }); });
  const n = PAGES.length;
  const build = $derived(env?.ws.build || '—');
  const st = v => !env ? ['', '…'] : v ? ['ok', '● ' + t('mzReady')] : ['no', '● ' + t('mzUnset')];
  const qst = () => env && qState(env) === 'nopack' ? ['no', '● ' + t('mzNoPack')] : st(env?.q.current);
  acts.about = {foot:() => `${n} / ${n} · ${build}`};
</script>

<section class="page pa" {hidden} aria-label={t('nav_about')}>
  <div class="mz-run"><span>{t('mzRun')}</span><span>{t('mzIssue')} · {build}</span></div>
  <div class="mz-plate">
    <h1 class="mz-name">VisitAPI</h1>
    <div class="mz-sub"><b>{t('mzWhat')}</b><span>{t('mzWhatD')}</span></div>
    <div class="mz-spec" data-tour={env ? 'i_spec' : null}>
      <span>{t('mzSpecB')}</span><b>{build}</b>
      <span>{t('mzSpecM')}</span><b>{n} / {n}</b>
      {#each [['mzSpecW', st(env?.ws.ok)], ['mzSpecQ', qst()]] as [k, cs]}
        <span>{t(k)}</span><b class={cs[0]}>{cs[1]}</b>
      {/each}
    </div>
  </div>
  <div class="mz-cols">
    <div class="mz-col"><Story {env} /></div>
    <div class="mz-col" data-tour={env ? 'i_mods' : null}><Toc /></div>
    <div class="mz-col"><Notes /><Colophon {env} /></div>
  </div>
</section>

<style>
  .pa{padding:22px 52px 40px}
  .mz-run{display:flex;align-items:center;gap:14px;padding-bottom:8px;border-bottom:1px solid var(--fg);font:600 8.5px/1 var(--f-mono);letter-spacing:.24em;color:var(--fg2)}
  .mz-run span:last-child{margin-left:auto;text-align:right}
  .mz-plate{position:relative;display:flex;align-items:flex-end;gap:28px;padding:10px 0 14px;border-bottom:3px double var(--fg)}
  .mz-name{margin:0;font:italic 400 clamp(84px,9.6vw,168px)/.86 var(--f-serif);letter-spacing:-.025em;padding-right:.06em;
    background:var(--grad);-webkit-background-clip:text;background-clip:text;color:transparent}
  .mz-sub{display:grid;gap:10px;padding-bottom:16px}
  .mz-sub b{font:600 22px/1.3 var(--f-zhs);letter-spacing:.2em;color:var(--fg)}
  :global(:root:lang(en)) .mz-sub b{font:italic 400 26px/1.2 var(--f-serif);letter-spacing:0}
  .mz-sub span{font:13px/1.6 var(--f-zh);color:var(--fg2)}
  .mz-spec{margin-left:auto;display:grid;grid-template-columns:auto auto;gap:7px 16px;padding-bottom:16px;font:600 8.5px/1.2 var(--f-mono);letter-spacing:.18em;color:var(--fg3)}
  .mz-spec b{font:500 12px/1.2 var(--f-mono);letter-spacing:0;color:var(--fg);white-space:nowrap}
  .mz-spec b.ok{color:var(--ok)}
  .mz-spec b.no{color:var(--warn)}
  .mz-cols{display:grid;grid-template-columns:minmax(0,1fr) minmax(0,1.35fr) minmax(0,1fr);margin-top:22px}
  .mz-col{min-width:0;padding:0 26px}
  .mz-col+.mz-col{border-left:1px solid var(--line3)}
  .mz-col:first-child{padding-left:0}
  .mz-col:last-child{padding-right:0}
  @media (max-width:1180px){
    .mz-cols{grid-template-columns:minmax(0,1fr)}
    .mz-col,.mz-col:first-child,.mz-col:last-child{padding:18px 0}
    .mz-col+.mz-col{border-left:0;border-top:1px solid var(--line3)}
    .mz-plate{flex-wrap:wrap}
    .mz-spec{margin-left:0}
  }
  @media (max-width:860px){.pa{padding:18px 12px 30px}}
</style>
