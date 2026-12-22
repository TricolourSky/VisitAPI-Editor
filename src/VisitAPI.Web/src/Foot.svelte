<script>
  import { t } from './lib/i18n.js';
  import { t as td } from './dialogue/copy.js';
  import { dlg, toggleSheet, sheetOn } from './lib/dialogue.svelte.js';
  import { ISSUE_CATS } from './lib/dlgedit.js';
  import { build, buildState, buildWarnSplit } from './lib/build.svelte.js';
  import { acts, shell } from './lib/shell.svelte.js';
  import { PAGE_EN, secNo } from './lib/pages.js';

  const page = $derived(shell.page);
  /* 导入 4.1.6 剧本的预览：还不在工作区里，写外面那份的完整路径 */
  const file = $derived(dlg.conv?.kind === 'import' ? dlg.conv.file : dlg.doc ? (dlg.ws.root ? dlg.ws.root + '\\' : '') + dlg.path.replace(/\//g, '\\') : '');
  const bs = $derived(buildState(build.last));
  const SYM = {ok:'✓', warn:'✓', bad:'✗', fail:'✗', skip:'—'};
  const tail = $derived.by(() => { if (bs !== 'warn') return ''; const w = buildWarnSplit(build.last, dlg.path); return ' · ' + td('b_warn_n', w.mine, w.others); });
  const n = $derived(dlg.iss.length);
  const cats = $derived(ISSUE_CATS.map(c => [c, dlg.iss.filter(x => x.cat === c).length]).filter(x => x[1]));
</script>

<footer class="bot">
  <div class="sec"><small>SEC</small><b>{secNo(page)}</b><small>{PAGE_EN[page]}</small></div>
  {#if page === 'dlg' && dlg.doc}
    <span class="bfile" title={file}>{file}</span>
    <div class="bst">
      {#if n}<button class="iss" type="button" aria-expanded={sheetOn('issues')} title={td('iss_open')} onclick={() => toggleSheet('issues')}>⚠ {td('iss_n', n)}<span>{cats.map(([c, k]) => td('ic_' + c) + ' ' + k).join(' · ')}</span></button>
      {:else}<span class="ok">✓ {td('st_ok', dlg.doc.order.length)}</span>{/if}
      {#if dlg.doc.warn.length}<span class="warn" title={dlg.doc.warn.join('\n')}>{t('st_warn', dlg.doc.warn.length)}</span>{/if}
      <span class="dim">{t('st_entry', dlg.R.entry.length)}</span>
      <button class="bld {bs}" type="button" aria-expanded={sheetOn('build')} title={td('buildT')} onclick={() => toggleSheet('build')}>{td('b_chip')} {build.running ? '…' : build.last ? SYM[bs] + ' ' + build.at + tail : '·'}</button>
      {#if dlg.conv}<span class="dirty on cv"><i></i>{td('cv_foot')}</span>
      {:else}<span class="dirty" class:on={acts.dlg?.dirty()}><i></i>{t(acts.dlg?.dirty() ? 'unsaved' : 'saved')}</span>{/if}
    </div>
  {:else if acts[page]?.foot}
    <span class="bpage" title={acts[page].foot()}>{acts[page].foot()}</span>
  {/if}
</footer>

<style>
  .bot{position:relative;display:flex;align-items:center;gap:16px;padding:0 30px;min-width:0;background:var(--paper)}
  .bot::before{content:"";position:absolute;left:30px;right:30px;top:0;height:1px;background:var(--line2)}
  .bot::after{content:"";position:absolute;left:30px;right:30px;top:1px;height:6px;pointer-events:none;opacity:.7;
    background:repeating-linear-gradient(90deg,var(--line3) 0 1px,transparent 1px 12px) left top/100% 3px no-repeat,repeating-linear-gradient(90deg,var(--line3) 0 1px,transparent 1px 120px) left top/100% 6px no-repeat}
  .sec{display:flex;align-items:baseline;gap:8px;white-space:nowrap}
  .sec small{font:600 7.5px/1 var(--f-mono);letter-spacing:.32em;color:var(--fg3)}
  .sec b{font:400 18px/1 var(--f-serif)}
  .bfile{min-width:0;font:500 10.5px/1 var(--f-mono);color:var(--fg3);white-space:nowrap;overflow:hidden;text-overflow:ellipsis}
  .bst{margin-left:auto;display:flex;align-items:center;gap:14px;font:500 11px/1 var(--f-zh);color:var(--fg2);white-space:nowrap;min-width:0}
  .ok{color:var(--ok)}
  .warn{color:var(--warn);cursor:help}
  .iss{display:inline-flex;align-items:center;gap:8px;height:24px;padding:0 9px;box-shadow:inset 0 0 0 1px color-mix(in srgb,var(--bad) 55%,transparent);color:var(--bad);font:700 11px/1 var(--f-zh);transition:background .2s;min-width:0}
  .iss span{font-weight:500;color:var(--fg2);max-width:34vw;overflow:hidden;text-overflow:ellipsis}
  .iss:hover,.iss[aria-expanded="true"]{background:color-mix(in srgb,var(--bad) 12%,transparent)}
  .bld{height:22px;padding:0 8px;box-shadow:inset 0 0 0 1px var(--line2);font:600 11px/1 var(--f-zh);color:var(--fg2)}
  .bld:hover,.bld[aria-expanded="true"]{box-shadow:inset 0 0 0 1px var(--acc);color:var(--fg)}
  .bld.ok{color:var(--ok)} .bld.warn{color:var(--warn)} .bld.bad,.bld.fail{color:var(--bad)}
  .dirty{display:inline-flex;align-items:center;gap:6px}
  .dirty i{width:6px;height:6px;border-radius:50%;background:var(--ok)}
  .dirty.on{color:var(--warn)}
  .dirty.on i{background:var(--warn);animation:blink 1.1s steps(2) infinite}
  .dirty.cv i{animation:none}
  .bpage{margin-left:auto;min-width:0;font:500 11px/1 var(--f-zh);color:var(--fg3);white-space:nowrap;overflow:hidden;text-overflow:ellipsis}
  @media (max-width:1560px){.dim{display:none}}
  @media (max-width:1320px){.bfile{display:none}}
  @media (max-width:860px){.bot{flex-wrap:wrap;padding:8px 12px;gap:8px}.bot::before{left:12px;right:12px}}
</style>
