<script>
  import { ui } from '../../lib/prefs.svelte.js';
  import { pad2 } from '../../lib/pages.js';
  import { mayRestore, restore, live, locLines, askText } from './restore.js';
  import { t } from './copy.js';

  let { e, swapped, ondone } = $props();
  let ask = $state(false), busy = $state(false), fx = $state(''), yes = $state();
  const d = $derived(new Date(e.time));
  const lines = $derived(locLines(e));
  async function go(){
    if (!await mayRestore(e)) return;
    ask = true; queueMicrotask(() => yes?.focus());
  }
  async function confirm(){
    busy = true;
    const r = await restore(e);
    if (r){ fx = r.revived ? 'used' : 'swapping'; await new Promise(f => setTimeout(f, ui.motion ? (r.revived ? 420 : 600) : 0)); }
    await ondone(e, r);
    ask = busy = false; fx = '';
  }
</script>

<div class="ck-t {fx}" class:gone={!e.live} class:sw={swapped}>
  <div class="ck-l">
    <span class="ck-k"><i></i>{t(e.live ? 'ckLive' : 'ckGone')}</span>
    <span class="ck-nm" title={e.name}>{live(e)}</span>
    <span class="ck-sub" title={e.full}>{e.dir || '—'}</span>
    <span class="ck-sub">{t(swapped ? 'ckStBack' : e.live ? 'ckStSwap' : 'ckStGone')}</span>
    {#each lines as s}<span class="ck-sub ck-locs" title={s}>{s}</span>{/each}
    {#if e.busy}<span class="ck-sub ck-busy" title={e.busy}>{t('ckBusy')}</span>{/if}
    <b class="ck-no">№ {pad2(e.no)}</b>
  </div>
  <div class="ck-r">
    {#if ask}
      <div class="ck-ask">{askText(e)}
        <div><button class="y" type="button" bind:this={yes} disabled={busy} onclick={confirm}>{t('ckYes')}</button><button type="button" disabled={busy} onclick={() => { ask = false; }}>{t('ckNo')}</button></div>
      </div>
    {:else}
      <span class="ck-k">{t('ckBak')}</span>
      <span class="ck-tm">{pad2(d.getHours())}:{pad2(d.getMinutes())}</span>
      <span class="ck-sub">{swapped ? t('ckSwapped') + ' · ' : ''}{d.getFullYear()}-{pad2(d.getMonth() + 1)}-{pad2(d.getDate())}</span>
      <button class="ck-go" type="button" data-tour={e.no === 1 ? 'k_do' : null} onclick={go}>{t(e.live ? 'ckSwap' : 'ckRevive')}</button>
    {/if}
  </div>
</div>

<style>
  .ck-t{position:relative;display:grid;grid-template-columns:minmax(0,1fr) 122px;margin-bottom:14px;filter:drop-shadow(0 6px 12px var(--sh));transition:opacity .4s,transform .4s var(--ease)}
  .ck-l,.ck-r{position:relative;min-width:0;min-height:112px;padding:12px 14px 10px;background:var(--plate)}
  .ck-l{padding-left:30px;
    -webkit-mask:radial-gradient(circle at 100% 0,#0000 7px,#000 7.5px) top right/100% 51% no-repeat,radial-gradient(circle at 100% 100%,#0000 7px,#000 7.5px) bottom right/100% 51% no-repeat;
    mask:radial-gradient(circle at 100% 0,#0000 7px,#000 7.5px) top right/100% 51% no-repeat,radial-gradient(circle at 100% 100%,#0000 7px,#000 7.5px) bottom right/100% 51% no-repeat}
  .ck-r{border-left:2px dotted var(--fg3);
    -webkit-mask:radial-gradient(circle at 0 0,#0000 7px,#000 7.5px) top left/100% 51% no-repeat,radial-gradient(circle at 0 100%,#0000 7px,#000 7.5px) bottom left/100% 51% no-repeat;
    mask:radial-gradient(circle at 0 0,#0000 7px,#000 7.5px) top left/100% 51% no-repeat,radial-gradient(circle at 0 100%,#0000 7px,#000 7.5px) bottom left/100% 51% no-repeat}
  .ck-l::before{content:"";position:absolute;left:10px;top:50%;width:10px;height:10px;margin-top:-5px;border-radius:50%;box-shadow:inset 0 0 0 2px var(--fg3)}
  .ck-k{display:flex;align-items:center;gap:6px;font:700 8px/1 var(--f-mono);letter-spacing:.22em;color:var(--fg2)}
  .ck-k i{width:6px;height:6px;border-radius:50%;background:var(--ok)}
  .ck-nm{display:block;margin:8px 0 4px;font:600 13px/1.3 var(--f-mono);color:var(--fg);overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
  .ck-sub{display:block;font:11px/1.45 var(--f-zh);color:var(--fg3);overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
  .ck-no{position:absolute;right:12px;bottom:6px;font:400 30px/1 var(--f-serif);color:var(--line3)}
  .ck-tm{display:block;margin:8px 0 2px;font:400 20px/1.1 var(--f-serif);color:var(--fg)}
  .ck-r .ck-sub{white-space:normal}
  .ck-l .ck-busy{color:var(--warn)}
  .ck-go{margin-top:8px;height:28px;width:100%;background:var(--tag);font:700 11.5px/1 var(--f-zh);color:var(--tag-ink);transition:filter .2s}
  .ck-go:hover{filter:brightness(1.18)}
  .gone .ck-l{background:transparent;box-shadow:inset 0 0 0 1.5px var(--warn);-webkit-mask:none;mask:none;outline:1.5px dashed var(--warn);outline-offset:-1.5px}
  .gone .ck-k{color:var(--warn)}
  .gone .ck-k i{background:var(--warn)}
  .gone .ck-nm{color:var(--fg2)}
  .gone .ck-go,.gone .ck-ask .y{background:var(--warn)}
  .sw .ck-r{background:color-mix(in srgb,var(--acc) 7%,var(--plate))}
  .ck-ask{display:grid;gap:8px;font:11.5px/1.5 var(--f-zh);color:var(--fg2);overflow-wrap:anywhere}
  .ck-ask div{display:flex;gap:4px}
  .ck-ask button{flex:1;height:26px;font:700 11px/1 var(--f-zh);box-shadow:inset 0 0 0 1px var(--line3);color:var(--fg)}
  .ck-ask .y{background:var(--tag);box-shadow:none;color:var(--tag-ink)}
  :global(.motion) .swapping .ck-l{animation:ckL .6s var(--ease)}
  :global(.motion) .swapping .ck-r{animation:ckR .6s var(--ease)}
  @keyframes ckL{50%{transform:translateX(30%) rotateY(70deg)}}
  @keyframes ckR{50%{transform:translateX(-60%) rotateY(-70deg)}}
  .used{opacity:0;transform:translateY(-10px) scale(.96)}
</style>
