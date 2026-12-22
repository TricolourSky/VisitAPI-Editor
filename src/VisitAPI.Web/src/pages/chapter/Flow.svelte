<script>
  import { Q, subConds } from '../../shared/quest/index.js';
  import { go } from '../../lib/shell.svelte.js';
  import { M, toggle } from '../quest/menu.svelte.js';
  import Menu from '../quest/Menu.svelte';
  import { reloadAsk } from '../quest/page.svelte.js';
  import DlgFlow from './DlgFlow.svelte';
  import SubFlow from './SubFlow.svelte';
  import Checks from './Checks.svelte';
  import { C, newChapter, delChapter, goQuest, chIssues, chDlgOpen } from './chap.svelte.js';
  import { drag } from './pan.svelte.js';
  import { t } from './copy.js';

  let { ch } = $props();
  let col = $state(), dlgRef = $state(), subRef = $state();
  const n = $derived((Q.rev, ch ? subConds(ch).length : 0));
  const iss = $derived((Q.rev, chIssues()));
  const errs = $derived(iss.filter(e => e.level === 'err').length);
  const open = $derived(!!ch && chDlgOpen(ch));
  function hdrag(e){
    if (e.button !== 0) return;
    e.preventDefault();
    const top = col.querySelector('.cz-up'), h0 = top.getBoundingClientRect().height, y0 = e.clientY, H = col.clientHeight;
    drag(ev => { C.flowTop = Math.max(120, Math.min(H - 200, h0 + ev.clientY - y0)); });
  }
</script>

<div class="cz-flow" bind:this={col}>
  <div class="cz-ph">
    <span class="nm">{t('ch_flow_dlg')}</span><s>DIALOGUE FLOW</s><span class="sp"></span>
    {#if open}<button class="add" type="button" onclick={() => dlgRef?.fit()}>{t('czFit')}</button><button class="add" type="button" onclick={() => go('dlg')}>{t('ch_flow_godlg')} →</button>{/if}
  </div>
  <div class="cz-tools">
    <button class="pri" type="button" data-tour="c_new" aria-expanded={M.at === 'c:new'} onclick={() => toggle('c:new', () => newChapter('c:new'))}>{t('ch_new')}</button>
    <button type="button" id="cDel" disabled={!ch} onclick={delChapter}>{t('czDel')}</button>
    <span class="sep"></span>
    <button type="button" data-ctoq disabled={!ch} title={t('ch_toquest')} onclick={() => goQuest(ch._id, 'prop')}>{t('czToQuest')}</button>
    <button class="ib" type="button" title={t('q_reload')} aria-label={t('q_reload')} onclick={reloadAsk}><svg viewBox="0 0 16 16" aria-hidden="true"><path d="M13 3.5v3h-3M12.6 6.5A5 5 0 1 0 13 10"/></svg></button>
  </div>
  <div class="cz-newm"><Menu at="c:new" /></div>
  <div class="cz-up" style:flex-basis={C.flowTop ? C.flowTop + 'px' : null}><DlgFlow {ch} bind:this={dlgRef} /></div>
  <!-- svelte-ignore a11y_no_static_element_interactions -->
  <div class="hsplit" title={t('czDragH')} onpointerdown={hdrag}></div>
  <div class="cz-ph">
    <span class="nm">{t('czFlowSub')}</span><s>SUB-QUEST FLOW</s>{#if ch}<u class:n0={!n}>{n}</u>{/if}<span class="sp"></span>
    {#if n}<button class="add" type="button" onclick={() => subRef?.fit()}>{t('czFit')}</button>{/if}
  </div>
  <div class="cz-dn">
    <SubFlow {ch} bind:this={subRef} />
    <button class="cz-pill" class:bad={errs > 0} class:ok={!iss.length} type="button" aria-expanded={C.chk} onclick={() => { C.chk = !C.chk; }}>
      <em>{errs ? 'ERR' : iss.length ? 'WARN' : 'OK'}</em>{t('czChk')} {iss.length || '✓'}</button>
    {#if C.chk}<Checks {ch} />{/if}
    {#if n}<span class="cz-hint">{t('czSubHint')}</span>{/if}
  </div>
</div>

<style>
  .cz-flow{position:relative;flex:1 1 auto;min-width:0;min-height:0;display:flex;flex-direction:column;border-left:1px solid var(--line2)}
  .cz-ph{flex:none;display:flex;align-items:center;gap:8px;height:34px;padding:0 20px;background:var(--plate);border-bottom:1px solid var(--line);font:700 9.5px/1 var(--f-mono);letter-spacing:.2em;color:var(--acc-hi);text-transform:uppercase}
  .cz-ph .nm::before{content:"/ "}
  .cz-ph s{text-decoration:none;font:500 8.5px/1 var(--f-mono);letter-spacing:.22em;color:var(--fg3)}
  .cz-ph u{text-decoration:none;padding:1px 5px;box-shadow:inset 0 0 0 1px var(--line2);font:600 9px/1.5 var(--f-mono);color:var(--fg3)}
  .cz-ph u.n0{opacity:.5}
  .cz-ph .sp{flex:1}
  .cz-ph .add{padding:4px 8px;font:600 10px/1 var(--f-mono);letter-spacing:.08em;color:var(--fg3);text-transform:none}
  .cz-ph .add:hover{background:var(--tag);color:var(--tag-ink)}
  .cz-tools{position:absolute;z-index:3;right:20px;top:46px;display:flex;align-items:center;gap:4px}
  .cz-tools button{display:flex;align-items:center;gap:7px;height:30px;padding:0 10px;background:color-mix(in srgb,var(--plate) 92%,transparent);box-shadow:inset 0 0 0 1px var(--line3);font:600 11px/1 var(--f-zh);color:var(--fg);white-space:nowrap;transition:box-shadow .2s,color .2s}
  .cz-tools button:hover,.cz-tools button[aria-expanded="true"]{color:var(--acc-hi);box-shadow:inset 0 0 0 1px var(--acc)}
  .cz-tools button.pri{background:var(--tag);color:var(--tag-ink);box-shadow:none}
  .cz-tools button.pri:hover,.cz-tools button.pri[aria-expanded="true"]{color:var(--tag-ink);filter:brightness(1.15)}
  .cz-tools button:disabled{opacity:.4;cursor:default}
  .cz-tools .ib{width:30px;padding:0;justify-content:center}
  .cz-tools .ib svg{width:14px;height:14px;fill:none;stroke:currentColor;stroke-width:1.5}
  .cz-tools .sep{width:1px;height:18px;margin:0 4px;background:var(--line2)}
  .cz-newm{position:absolute;z-index:5;right:20px;top:82px;width:min(440px,70%)}
  .cz-newm :global(.wm){background:var(--plate);box-shadow:0 0 0 1px var(--line3),0 14px 30px var(--sh)}
  .cz-up{position:relative;flex:0 0 46%;min-height:120px}
  .cz-dn{position:relative;flex:1 1 0;min-height:120px}
  .hsplit{flex:none;display:grid;place-items:center;height:12px;background:var(--plate);border-top:1px solid var(--line);border-bottom:1px solid var(--line);cursor:ns-resize;touch-action:none}
  .hsplit::after{content:"";height:3px;width:46px;background:repeating-linear-gradient(90deg,var(--line3) 0 3px,transparent 3px 6px)}
  .hsplit:hover::after{background:repeating-linear-gradient(90deg,var(--acc) 0 3px,transparent 3px 6px)}
  .cz-pill{position:absolute;z-index:4;left:20px;bottom:16px;display:flex;align-items:center;gap:8px;height:28px;padding:0 10px;background:var(--plate);box-shadow:inset 0 0 0 1px color-mix(in srgb,var(--warn) 55%,transparent);font:700 11px/1 var(--f-zh);color:var(--warn);white-space:nowrap}
  .cz-pill em{font:700 8px/1.6 var(--f-mono);font-style:normal;letter-spacing:.14em;padding:0 5px;color:#fff;background:var(--warn)}
  .cz-pill.bad{color:var(--bad);box-shadow:inset 0 0 0 1px color-mix(in srgb,var(--bad) 55%,transparent)}
  .cz-pill.bad em{background:var(--bad)}
  .cz-pill.ok{color:var(--ok);box-shadow:inset 0 0 0 1px color-mix(in srgb,var(--ok) 55%,transparent)}
  .cz-pill.ok em{background:var(--ok)}
  .cz-pill:hover,.cz-pill[aria-expanded="true"]{background:var(--ink2)}
  .cz-hint{position:absolute;z-index:3;right:20px;bottom:18px;max-width:60%;overflow:hidden;text-overflow:ellipsis;white-space:nowrap;font:500 9px/1 var(--f-mono);letter-spacing:.14em;color:var(--fg3);pointer-events:none}
  @media (max-width:1180px){.cz-flow{flex:none;min-height:720px;border-left:0;border-top:1px solid var(--line2)}}
</style>
