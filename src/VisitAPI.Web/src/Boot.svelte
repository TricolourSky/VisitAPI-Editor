<script>
  import { onMount, untrack } from 'svelte';
  import { shell } from './lib/shell.svelte.js';
  import { dlg } from './lib/dialogue.svelte.js';
  import { ui } from './lib/prefs.svelte.js';
  import { t } from './dialogue/copy.js';

  let on = $state(false), leave = $state(false), strap = $state(), fly = $state(''), round = $state(0), timers = [];
  const clear = () => { timers.forEach(clearTimeout); timers = []; };
  function play(){ if (!ui.motion) return; clear(); fly = ''; leave = false; on = true; round++; timers.push(setTimeout(end, 3000)); }
  function end(){
    if (!on || leave) return;
    clear();
    const s = document.querySelector('.vstrap'), f = strap?.getBoundingClientRect(), e = s?.getBoundingClientRect();
    if (e && f && e.width && f.width) fly = `translate(${e.left - f.left}px,${e.top - f.top}px) scale(${e.width / f.width},${e.height / f.height})`;
    leave = true;
    timers.push(setTimeout(() => { on = false; leave = false; fly = ''; }, 950));
  }
  onMount(() => { if (!window.__QUIET) play(); });
  $effect(() => { if (shell.boot) untrack(play); });
  const x = (s, d) => `<svg viewBox="0 0 10 10" style="width:${s}cqh;height:${s}cqh"><path pathLength="1" style="--dl:${d.toFixed(2)}s" d="M1 1 9 9"/><path pathLength="1" style="--dl:${(d + .09).toFixed(2)}s" d="M9 1 1 9"/></svg>`;
  const spec = $derived([['specBuild', String(dlg.ws.build || '—').split('+')[0]], ['specWs', (dlg.ws.root || '').split(/[\\/]/).filter(Boolean).pop() || '—'],
    ['specSkin', ui.skin === 'crimson' ? '赤 Crimson' : '苍 Azure'], ['specLang', ui.lang === 'en' ? 'English' : '中文']]);
</script>

{#if on}
  {#key round}
    <div class="boot" class:leave role="presentation" onclick={end}>
      <div class="b-card">
        <div class="b-lab"><b>VISITAPI EDITOR</b><span>{t('bootSub')}</span></div>
        <div class="b-vt" aria-hidden="true">VISITAPI — DIALOGUE ARCHIVE · AZURE / CRIMSON</div>
        <div class="b-title"><i>The</i><span>VisitAPI</span><span>Editor</span>
          <div class="b-sub"><i class="dash"></i><span>{t('bootSub2')}</span><i class="xs"></i></div>
          <p class="b-poem">{t('bootPoem')}</p></div>
        <div class="b-xg" aria-hidden="true">
          <div class="s">{@html Array.from({length:6}, (_, i) => x(1.6, .5 + i * .1)).join('')}</div>
          <div class="l">{@html Array.from({length:6}, (_, i) => x(2.7, .55 + i * .1)).join('')}</div>
        </div>
        <div class="b-spec">{#each spec as [k, v], i}<div style:--d="{(1.55 + i * .1).toFixed(2)}s"><small>{t(k)}</small><b>{v}</b></div>{/each}</div>
      </div>
      <div class="b-strap" bind:this={strap} style:transform={fly || null} aria-hidden="true">
        {#each [7, 20, 33, 64, 77, 90] as y, i}<i class="ey" style:top="{y}%" style:--d="{(.75 + i * .08).toFixed(2)}s"></i>{/each}
        <i class="b-buckle"><b></b></i>
      </div>
      <div class="b-name" aria-hidden="true"><b>03</b><span><small>SECTION · DIALOGUE</small><small>对话 / 苍 × 赤</small></span></div>
      <div class="b-skip">{t('bootSkip')}</div>
      <div class="b-bar"><i></i></div>
    </div>
  {/key}
{/if}

<style>
  .boot{position:absolute;inset:0;z-index:50;overflow:hidden;cursor:pointer;user-select:none;container-type:size}
  .boot::before{content:"";position:absolute;inset:0;background:var(--void);transition:opacity .6s ease-in}
  .boot>*{position:absolute}
  .b-card{left:6cqw;top:8cqh;right:21cqw;bottom:21cqh;background:linear-gradient(160deg,var(--bg-a),var(--paper) 55%,var(--bg-b));box-shadow:0 30px 90px rgba(20,28,60,.26);
    outline:1.5px dashed rgba(255,255,255,.6);outline-offset:11px;animation:cardIn .7s .05s var(--ease) backwards}
  .b-vt{position:absolute;left:1.7cqw;top:6cqh;writing-mode:vertical-rl;font:600 9px/1 var(--f-mono);letter-spacing:.34em;color:var(--fg3);white-space:nowrap;animation:bUp .6s .9s var(--ease) backwards}
  @keyframes cardIn{from{opacity:0;transform:translateY(26px)}}
  .b-lab{position:absolute;left:5cqw;top:6cqh;display:grid;gap:10px;animation:bUp .6s .7s var(--ease) backwards}
  .b-lab b{display:flex;align-items:center;gap:9px;font:700 11px/1 var(--f-mono);letter-spacing:.3em;color:var(--fg)}
  .b-lab b::before{content:"";width:8px;height:8px;background:var(--acc)}
  .b-lab span{font:500 10px/1 var(--f-mono);letter-spacing:.24em;color:var(--fg3)}
  .b-title{position:absolute;left:5cqw;top:52%;translate:0 -50%;display:grid;justify-items:start;gap:4px;color:var(--navy)}
  .b-title>i{font:italic 400 clamp(24px,2.8cqw,52px)/1 var(--f-serif);opacity:.6;animation:bUp .6s .6s var(--ease) backwards}
  .b-title>span{font:500 clamp(48px,6.4cqw,122px)/.92 var(--f-serif);letter-spacing:-.01em;white-space:nowrap;
    background:var(--grad);-webkit-background-clip:text;background-clip:text;color:transparent;animation:bWipe .8s .72s var(--ease-io) backwards}
  .b-title>span+span{margin-left:1.15em;animation-delay:.88s}
  @keyframes bWipe{from{clip-path:inset(0 100% 0 0);transform:translateX(-14px)}to{clip-path:inset(-10% -4% -10% 0)}}
  .b-sub{display:flex;align-items:center;gap:16px;margin-top:20px;font:500 clamp(14px,1.4cqw,24px)/1 var(--f-zhs);letter-spacing:.5em;color:var(--fg);animation:bUp .6s 1.1s var(--ease) backwards}
  .b-sub .dash{width:44px;height:1px;background:currentColor}
  .b-sub .xs{width:.62em;height:.62em;color:var(--acc);--xw:1px}
  .b-poem{margin:14px 0 0;font:400 clamp(13px,1.1cqw,18px)/1.8 var(--f-zhs);letter-spacing:.16em;color:var(--fg2);animation:bUp .6s 1.25s var(--ease) backwards}
  .b-spec{position:absolute;right:4cqw;bottom:8cqh;display:grid;min-width:15em;border-top:2px solid var(--fg)}
  .b-spec div{display:flex;align-items:baseline;justify-content:space-between;gap:28px;padding:9px 0 8px;border-bottom:1px solid var(--line2);animation:bUp .5s var(--d) var(--ease) backwards}
  .b-spec small{font:600 9px/1 var(--f-mono);letter-spacing:.2em;color:var(--fg3)}
  .b-spec b{font:500 clamp(18px,1.7cqw,30px)/1 var(--f-serif);letter-spacing:.01em;color:var(--fg)}
  .b-xg{position:absolute;right:4cqw;top:6cqh;display:flex;gap:2cqh}
  .b-xg>div{display:grid;justify-items:center;gap:1.4cqh}
  .b-xg :global(svg){display:block;overflow:visible}
  .b-xg :global(path){fill:none;stroke-linecap:round;stroke-dasharray:1;stroke-dashoffset:1;animation:stIn .14s var(--dl) linear forwards}
  .b-xg .s :global(path){stroke:var(--stitch);stroke-width:.9}
  .b-xg .l :global(path){stroke:var(--peri);stroke-width:.72}
  .b-xg .l :global(svg:first-child path){stroke:var(--acc)}
  @keyframes stIn{to{stroke-dashoffset:0}}
  .b-strap{left:58cqw;top:3cqh;bottom:9cqh;width:3.4cqh;transform-origin:0 0;
    background:repeating-linear-gradient(0deg,rgba(255,255,255,.04) 0 1px,transparent 1px 3px),var(--strap);box-shadow:0 18px 40px rgba(10,14,30,.3);
    animation:strapIn .55s .35s var(--ease-io) backwards;transition:transform .85s var(--ease-io),opacity .3s .6s}
  .b-strap::before{content:"";position:absolute;inset:0 .5cqh;border:0 dashed rgba(255,255,255,.22);border-width:0 1px}
  @keyframes strapIn{from{clip-path:inset(0 0 100% 0)}to{clip-path:inset(0 0 0 0)}}
  .ey{position:absolute;left:50%;width:1.2cqh;height:1.2cqh;margin-left:-.6cqh;border-radius:50%;box-shadow:0 0 0 .3cqh #c9cfdc;animation:eyIn .28s var(--d) cubic-bezier(.4,1.8,.6,1) backwards}
  @keyframes eyIn{from{transform:scale(0)}}
  .b-buckle{position:absolute;left:-1.6cqh;right:-1.6cqh;top:46%;height:9cqh}
  .b-buckle::before,.b-buckle::after{content:"";position:absolute;left:0;right:0;height:50%;border-radius:.7cqh;background:#2c2f38;box-shadow:0 0 0 1px #0d0e11,0 8px 18px rgba(0,0,0,.3)}
  .b-buckle::before{top:0;animation:bkA .42s 1.35s cubic-bezier(.5,1.7,.6,1) backwards}
  .b-buckle::after{bottom:0;background:#23252d;animation:bkB .42s 1.35s cubic-bezier(.5,1.7,.6,1) backwards}
  @keyframes bkA{from{transform:translateY(-70%)}}
  @keyframes bkB{from{transform:translateY(70%)}}
  .b-buckle b{position:absolute;z-index:1;left:50%;top:1.1cqh;width:2.4cqh;height:2.4cqh;margin-left:-1.2cqh;border:2px solid #dfe4ee;
    background:linear-gradient(45deg,transparent 45%,#dfe4ee 45% 55%,transparent 55%),linear-gradient(-45deg,transparent 45%,#dfe4ee 45% 55%,transparent 55%);
    animation:bUp .3s 1.7s ease-out backwards}
  .b-name{right:3.2cqw;bottom:2.6cqh;display:flex;align-items:flex-end;gap:2cqh;color:var(--navy)}
  .b-name b{font:400 14cqh/.76 var(--f-serif);letter-spacing:-.03em;animation:nmIn .8s 1.35s var(--ease-io) backwards}
  .b-name span{display:grid;gap:9px;padding-bottom:.6cqh;font:600 10px/1 var(--f-mono);letter-spacing:.26em;animation:bUp .6s 1.6s var(--ease) backwards}
  @keyframes nmIn{from{clip-path:inset(0 0 0 100%);transform:translateX(24px)}to{clip-path:inset(-10% 0 -10% 0)}}
  @keyframes bUp{from{opacity:0;transform:translateY(8px)}}
  .b-skip{left:6cqw;bottom:3.6%;font:500 9.5px/1 var(--f-mono);letter-spacing:.2em;color:#fff;opacity:.75}
  .b-bar{left:0;right:0;bottom:0;height:3px;background:rgba(255,255,255,.18)}
  .b-bar i{position:absolute;inset:0;background:var(--navy);transform-origin:left;transform:scaleX(0);animation:fill 2.8s .2s var(--ease-io) forwards}
  @keyframes fill{to{transform:scaleX(1)}}
  .boot.leave::before,.boot.leave>:not(.b-strap){opacity:0;transition:opacity .4s ease-out}
  .boot.leave .b-strap{opacity:0}
</style>
