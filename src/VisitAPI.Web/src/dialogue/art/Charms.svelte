<script>
  import { dlg } from '../../lib/dialogue.svelte.js';
  import { ui } from '../../lib/prefs.svelte.js';
  import { charmHTML } from './charm.js';

  let box = $state(), html = $state(''), tick = $state(0), key = '';
  function place(){
    const Z = box?.parentElement?.getBoundingClientRect(), q = s => box.parentElement.querySelector(s);
    const tl = q('.tt-l'), tr = q('.tt-r'), p = q('.plate'); if (!Z?.width || !tl || !tr || !p?.offsetWidth) return;
    const rel = e => { const b = e.getBoundingClientRect(); return {l:b.left - Z.left, t:b.top - Z.top, r:b.right - Z.left, b:b.bottom - Z.top}; };
    const P = rel(p), T = rel(tl), Q = rel(tr);
    const obs = [T, Q, ...['.st-num', '.mn'].map(q).filter(e => e && getComputedStyle(e).visibility !== 'hidden').map(rel)];
    const L = Math.max(P.l + 30, T.r + 56), R = Math.min(P.r - 30, Q.l - 56);
    const room = x => Math.min(P.t - 14, ...obs.filter(o => o.l - 12 < x + 24 && o.r + 12 > x - 24).map(o => o.t - 10));
    const ok = []; for (let x = L; x <= R; x += 30) if (room(x) >= 24 + 62) ok.push(x);
    const k = Math.min(3, ok.length, Math.floor((R - L) / 150) + 1);
    const at = Array.from({length:k}, (_, i) => ok[k < 2 ? 0 : Math.round(i * (ok.length - 1) / (k - 1))]);
    const CHAIN = [56, 100, 74];
    const set = at.map((x, i) => [x, Math.round(Math.max(24, Math.min(CHAIN[i], room(x) - 62)))]), nk = set.join('|');
    if (nk === key) return;
    key = nk; html = set.map(([x, len], i) => charmHTML(['bk', 'x', 'v'][i], x, 0, len, i)).join('');
  }
  $effect(() => { dlg.cur; dlg.beat; dlg.snap; ui.lang; tick; setTimeout(place, 0); });
  $effect(() => { const ro = new ResizeObserver(() => { tick++; }); ro.observe(box.parentElement); return () => ro.disconnect(); });
  $effect(() => {
    dlg.cur;
    if (!ui.motion || !box) return;
    box.querySelectorAll('.chj').forEach((j, i) => { j.classList.remove('jolt'); void j.offsetWidth; setTimeout(() => j.classList.add('jolt'), i * 110); });
  });
</script>

<div class="charms" bind:this={box} aria-hidden="true">{@html html}</div>

<style>
  .charms{position:absolute;inset:0;z-index:1;pointer-events:none}
</style>
