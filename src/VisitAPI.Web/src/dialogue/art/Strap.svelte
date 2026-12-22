<script>
  import { dlg } from '../../lib/dialogue.svelte.js';
  import { charmHTML } from './charm.js';

  let box = $state(), html = $state(''), top = $state(0), show = $state(false), charm = $state(false), tick = $state(0), drawnW = 0;
  function place(){
    const area = box?.parentElement, p = area?.querySelector('.plate'); if (!p || !p.offsetWidth) return;
    const W = area.clientWidth, H = area.clientHeight, pb = p.offsetTop + p.offsetHeight, room = H - pb;
    show = room >= 84 && W >= 420; if (!show) return;
    const y = pb + 44 + Math.max(0, (room - 52 - 14 - 76) * .45), x0 = 72, span = W - x0;
    top = Math.round(y); charm = H - (y + 36) >= 66;
    if (drawnW === W) return;
    drawnW = W;
    const bx = x0 + span * .3, p1 = x0 + span * .52, p2 = x0 + span * .66, dx = x0 + span * .84, ey = [];
    for (let x = x0 + 34; x < W - 10; x += 150) if ([bx, p1, p2, dx].every(b => Math.abs(b - x) > 40)) ey.push(x);
    html = `<svg width="${W}" height="44" viewBox="0 0 ${W} 44"><defs><pattern id="wv" width="3" height="14" patternUnits="userSpaceOnUse"><rect width="1" height="14" fill="rgba(255,255,255,.05)"/></pattern></defs>`
      + `<rect class="wb" x="${x0}" y="8" width="${span}" height="14"/><rect x="${x0}" y="8" width="${span}" height="14" fill="url(#wv)"/><path class="st" d="M${x0 + 4} 10.5H${W}M${x0 + 4} 19.5H${W}"/>`
      + ey.map(x => `<circle class="ey" cx="${x}" cy="15" r="3.3"/>`).join('') + `<path class="dr" d="M${dx - 6} 21v9a6 6 0 0 0 12 0v-9"/>`
      + `<rect class="b1" x="${bx - 27}" y="3" width="27" height="24" rx="4"/><path class="bx" d="M${bx - 21} 9h13v12h-13zM${bx - 21} 9l13 12M${bx - 8} 9l-13 12"/>`
      + `<rect class="b4" x="${bx}" y="5" width="20" height="20" rx="3"/><path class="b5" d="M${bx + 6} 10v10M${bx + 10} 10v10M${bx + 14} 10v10"/>`
      + `<g transform="translate(${p1} 15)"><path class="xs0" d="M-6.5 -6.5 6.5 6.5M6.5 -6.5-6.5 6.5"/><path class="xs1" d="M-6.5 -6.5 6.5 6.5M6.5 -6.5-6.5 6.5"/></g>`
      + `<g transform="translate(${p2 - 9} 1)"><path class="tg" d="M3 6 9 1.5 15 6v22H3z"/><path class="tv" d="M5.8 10 9 18 12.2 10"/></g></svg>`
      + `<b class="sh" style="left:${x0}px;width:${span}px"><i style="--sx:${span + 10}px"></i></b>` + charmHTML('pk', dx, 36, 6, 3)
      + `<i class="glt" style="left:${p1 + 7}px;top:5px;--tw:11s;--td:-6s"></i><i class="glt" style="left:${p2 + 6}px;top:4px;--tw:13s;--td:-1s"></i>`;
  }
  $effect(() => { dlg.cur; dlg.beat; tick; place(); });
  $effect(() => { const ro = new ResizeObserver(() => { tick++; }); ro.observe(box.parentElement); return () => ro.disconnect(); });
</script>

<div class="bstrap" class:nocharm={!charm} bind:this={box} style:top="{top}px" style:visibility={show ? 'visible' : 'hidden'} aria-hidden="true">{@html html}</div>

<style>
  .bstrap{position:absolute;left:0;right:0;height:44px;pointer-events:none}
  .bstrap.nocharm :global(.chm){visibility:hidden}
</style>
