<script>
  import Top from './Top.svelte';
  import Foot from './Foot.svelte';
  import Dialog from './Dialog.svelte';
  import Tour from './Tour.svelte';
  import Boot from './Boot.svelte';
  import Fabric from './Fabric.svelte';
  import { PAGE_LOAD, anyDirty } from './pages/index.js';
  import { ui } from './lib/prefs.svelte.js';
  import { conn, connect } from './lib/live.svelte.js';
  import { boot } from './lib/dialogue.svelte.js';
  import { buildBusy } from './lib/build.svelte.js';
  import { acts, shell, toast, untoast } from './lib/shell.svelte.js';
  import { t } from './lib/i18n.js';

  const comps = $state({});
  connect(); boot();
  $effect(() => { const p = shell.page; if (!comps[p]) PAGE_LOAD[p]().then(m => { comps[p] = m.default; }); });

  window.__vapiDirty = anyDirty;
  /* 编译在跑 / 有补编在排队：编辑器窗口关之前问 __vapiBusy，是就先不关、等它编完（EditorWindow.WaitBuild）；等的时候窗口叫 __vapiClosing(true)
     挂一句提示（窗口最多等 60 秒），编完叫 __vapiClosing(false) 收掉（作者选了不关时那句不能还挂着） */
  window.__vapiBusy = buildBusy;
  let waitNote = 0;
  window.__vapiClosing = (on = true) => { untoast(waitNote); waitNote = on ? toast(t('closing_wait'), '', 60000) : 0; };
  function keys(e){
    if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 's'){ e.preventDefault(); acts[shell.page]?.save?.(); }
  }
  const leave = e => { if (anyDirty() || buildBusy()){ e.preventDefault(); e.returnValue = ''; } };
</script>

<svelte:window onkeydown={keys} onbeforeunload={leave} />
<div class="win" class:still={!ui.motion} class:motion={ui.motion}>
  <Fabric />
  <Top />
  {#each Object.keys(comps) as p (p)}
    {@const Page = comps[p]}
    <Page page={p} hidden={p !== shell.page} />
  {/each}
  <Foot />
  <div class="toasts" aria-live="polite">{#each shell.toasts as x (x.id)}<div class="toast {x.kind}">{x.msg}</div>{/each}</div>
  <Tour />
  <Boot />
  {#if shell.wipe}<div class="wipe" style:background-color={shell.wipe === 'crimson' ? '#c4304a' : '#3d5bd9'}><b>{shell.wipe === 'crimson' ? '赤' : '苍'}</b><small>{shell.wipe === 'crimson' ? 'Crimson' : 'Azure'}</small></div>{/if}
  <Dialog />
  {#if conn.dead}
    <div class="dead" role="alertdialog" aria-labelledby="deadT"><div><b id="deadT">{t('srv_gone')}</b><span>{t('srv_gone_x')}</span></div></div>
  {/if}
</div>

<style>
  .win{position:relative;height:100%;min-height:660px;display:grid;grid-template-rows:66px minmax(0,1fr) 34px;
    background:linear-gradient(160deg,var(--bg-a) 0%,var(--paper) 52%,var(--bg-b) 100%);
    box-shadow:0 0 0 1px var(--line),0 40px 90px var(--sh);overflow:hidden;isolation:isolate}
  .toasts{position:absolute;z-index:40;right:30px;bottom:48px;display:grid;justify-items:end;gap:8px;pointer-events:none}
  .toast{max-width:480px;padding:9px 14px;background:var(--tag);color:var(--tag-ink);box-shadow:0 12px 30px var(--sh);font:12.5px/1.5 var(--f-zh)}
  .toast.bad{background:var(--bad)}
  .toast.ok{background:var(--ok)}
  :global(.motion) .toast{animation:toastIn .3s var(--ease) both}
  @keyframes toastIn{from{opacity:0;transform:translateY(8px)}}
  .wipe{position:absolute;inset:0;z-index:60;display:grid;place-content:center;justify-items:center;gap:6px;pointer-events:none;overflow:hidden;color:#fff;animation:wipe .9s var(--ease-io) forwards}
  .wipe b{font:900 clamp(96px,16vw,260px)/1 var(--f-zhs);animation:wipeT .9s var(--ease-io) both}
  .wipe small{font:500 italic clamp(18px,2.4vw,40px)/1 var(--f-serif);animation:wipeT .9s var(--ease-io) both}
  @keyframes wipe{0%{clip-path:polygon(0 0,0 0,-20% 100%,-20% 100%)}42%,58%{clip-path:polygon(0 0,120% 0,100% 100%,-20% 100%)}100%{clip-path:polygon(120% 0,120% 0,100% 100%,100% 100%)}}
  @keyframes wipeT{from{transform:translateX(-6%)}to{transform:translateX(6%)}}
  .dead{position:absolute;inset:0;z-index:70;display:grid;place-items:center;background:var(--veil)}
  .dead>div{display:grid;gap:10px;max-width:440px;padding:22px 26px;background:var(--plate);box-shadow:0 0 0 1px var(--line2),0 30px 70px var(--sh);border-left:3px solid var(--bad)}
  .dead b{font:600 16px/1.3 var(--f-zhs);letter-spacing:.12em}
  .dead span{font:13px/1.7 var(--f-zh);color:var(--fg2)}
  @media (max-width:860px){.win{height:auto;min-height:0;grid-template-rows:auto auto auto}}
</style>
