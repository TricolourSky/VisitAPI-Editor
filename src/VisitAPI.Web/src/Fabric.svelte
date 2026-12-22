<script>
  import { untrack } from 'svelte';
  import { ui } from './lib/prefs.svelte.js';

  let box = $state(), url = $state(''), tick = $state(0), T = 0;
  function draw(){
    const W = box?.clientWidth, H = box?.clientHeight; if (!W || !H) return;
    const cs = getComputedStyle(box), v = k => cs.getPropertyValue(k).trim(), f = x => x.toFixed(1);
    const quad = (pts, fill, op) => `<path d="M${pts.map(([x, y]) => f(x * W) + ' ' + f(y * H)).join('L')}Z" fill="${fill}" opacity="${op}"/>`;
    const folds = [.04, .15, .28, .41, .56].map((x, i) => { const w = W * (.05 + i % 2 * .025), k = `transform="skewX(${i % 2 ? -5 : 4})"`;
      return `<rect x="${f(x * W)}" y="${f(-.05 * H)}" width="${f(w)}" height="${f(H * .8)}" fill="url(#fold)" ${k}/><rect x="${f(x * W + w * .55)}" y="${f(-.05 * H)}" width="${f(w)}" height="${f(H * .8)}" fill="url(#shade)" ${k}/>`; }).join('');
    const svg = `<svg xmlns="http://www.w3.org/2000/svg" width="${W}" height="${H}" viewBox="0 0 ${W} ${H}" preserveAspectRatio="none"><defs>`
      + [['F', W / 130], ['N', W / 70], ['R', W / 500]].map(([k, s]) => `<filter id="${k}" x="-20%" y="-20%" width="140%" height="140%"><feGaussianBlur stdDeviation="${f(s)}"/></filter>`).join('')
      + `<linearGradient id="fold" x1="0" x2="1"><stop offset="0" stop-color="#fff" stop-opacity="0"/><stop offset=".5" stop-color="#fff" stop-opacity=".95"/><stop offset="1" stop-color="#fff" stop-opacity="0"/></linearGradient>`
      + `<linearGradient id="shade" x1="0" x2="1"><stop offset="0" stop-color="${v('--peri')}" stop-opacity="0"/><stop offset=".5" stop-color="${v('--peri')}" stop-opacity=".3"/><stop offset="1" stop-color="${v('--peri')}" stop-opacity="0"/></linearGradient>`
      + `<linearGradient id="fade" x1="0" x2="0" y1="0" y2="1"><stop offset="0" stop-color="#fff"/><stop offset="1" stop-color="#fff" stop-opacity="0"/></linearGradient>`
      + `<mask id="fm"><rect width="${W}" height="${H * .75}" fill="url(#fade)"/></mask>`
      + `<radialGradient id="L" cx=".26" cy=".02" r=".8"><stop offset="0" stop-color="#fff" stop-opacity=".85"/><stop offset="1" stop-color="#fff" stop-opacity="0"/></radialGradient></defs>`
      + `<g filter="url(#F)" mask="url(#fm)">${folds}</g><rect width="${W}" height="${H}" fill="url(#L)"/>`
      + `<g filter="url(#N)">${quad([[-.08, .84], [.3, .77], [.39, 1.08], [-.08, 1.08]], '#ffffff', .95)}${quad([[-.08, .88], [.27, .82], [.35, 1.08], [-.08, 1.08]], v('--peri'), .95)}`
      + `${quad([[-.08, .92], [.23, .87], [.3, 1.08], [-.08, 1.08]], v('--char'), 1)}</g>`
      + `<g filter="url(#R)" opacity=".6"><path d="M${f(-.02 * W)} ${f(.66 * H)}C${f(.1 * W)} ${f(.6 * H)} ${f(.2 * W)} ${f(.72 * H)} ${f(.34 * W)} ${f(1.02 * H)}" fill="none" stroke="${v('--acc')}" stroke-width="${f(W * .005)}"/></g></svg>`;
    url = `url("data:image/svg+xml,${encodeURIComponent(svg)}")`;
  }
  $effect(() => { ui.skin; tick; clearTimeout(T); if (untrack(() => url)) T = setTimeout(draw, 200); else draw(); });
  $effect(() => { const ro = new ResizeObserver(() => { tick++; }); ro.observe(box); return () => ro.disconnect(); });
</script>

<div class="bgfx" bind:this={box} aria-hidden="true"><div class="atm" style:background-image={url || null}></div><i class="gr"></i></div>

<style>
  .bgfx{position:absolute;inset:0;z-index:-1;pointer-events:none;overflow:hidden}
  .atm{position:absolute;inset:0;background:center/100% 100% no-repeat}
  :global(.motion) .atm{animation:atmB 30s ease-in-out infinite alternate}
  @keyframes atmB{to{transform:translateY(-14px)}}
  .gr{position:absolute;inset:0;opacity:.06;mix-blend-mode:overlay;
    background-image:url("data:image/svg+xml;utf8,<svg xmlns='http://www.w3.org/2000/svg' width='180' height='180'><filter id='n'><feTurbulence type='fractalNoise' baseFrequency='.85' numOctaves='2' stitchTiles='stitch'/><feColorMatrix values='0 0 0 0 .5 0 0 0 0 .5 0 0 0 0 .5 0 0 0 1 0'/></filter><rect width='180' height='180' filter='url(%23n)'/></svg>")}
</style>
