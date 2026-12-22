<script>
  import { dlg, beatsOf } from '../../lib/dialogue.svelte.js';
  import { shell } from '../../lib/shell.svelte.js';
  import { ui } from '../../lib/prefs.svelte.js';
  import { esc } from '../../lib/dlg.js';

  let box = $state(), timer = 0;
  function snip(id){
    const n = dlg.doc.nodes[id], b = n && beatsOf(n)[0], s = b ? [...String(b.k === 'npc' ? n.npc : b.x.text).replace(/\s+/g, ' ').trim()] : [];
    return s.length > 16 ? s.slice(0, 16).join('') + '…' : s.join('');
  }
  function spawn(){
    const Z = box.parentElement.getBoundingClientRect(), M = box.getBoundingClientRect();
    if (!Z.width || box.querySelectorAll('.fo').length >= 14) return;
    const R = (a, b) => a + Math.random() * (b - a), v = Math.random(), card = v < .12;
    let W = R(10, 16), H = W, r = R(-180, 180), d = R(7, 11), o = .92, cls = 'x' + (v < .3 ? ' a' : v < .58 ? ' p' : ''), html = '';
    if (card){
      const id = dlg.doc.order[Math.floor(Math.random() * dlg.doc.order.length)], tx = snip(id);
      if (!tx) return;
      W = 250; H = 30; r = R(-5, 5); d = R(8, 10); o = 1; cls = 'cd'; html = `<b>${esc(id)}</b>${esc(tx)}`;
    }
    const q = s => [...box.parentElement.querySelectorAll(s)].filter(e => e.offsetWidth && getComputedStyle(e).visibility !== 'hidden').map(e => e.getBoundingClientRect());
    const busy = q('.plate, .tt-l, .tt-r, .mn, .fig, .xg, .bstrap svg').concat(q('.chs').map(b => card ? {left:b.left - 40, right:b.right + 40, top:b.top - 20, bottom:b.bottom + 170} : b));
    const hit = (x, y) => busy.some(b => x < b.right + 12 && x + W > b.left - 12 && y < b.bottom + 12 && y + H > b.top - 12);
    let x, y, k = 8;
    do { x = Z.left + 90 + Math.random() * (Z.width - 110 - W); y = Z.top + 24 + Math.random() * (Z.height - 48 - H); } while (k-- > 0 && hit(x, y));
    if (k < 0) return;
    const el = document.createElement('i');
    el.className = 'fo ' + cls; el.innerHTML = html;
    el.style.cssText = `left:${(x - M.left).toFixed(0)}px;top:${(y - M.top).toFixed(0)}px;${card ? '' : `width:${W.toFixed(1)}px;height:${H.toFixed(1)}px;`}`
      + `--r:${r.toFixed(0)}deg;--d:${d.toFixed(1)}s;--o:${o};--dx:${R(-30, 30).toFixed(0)}px;--dy:${(-R(80, 150)).toFixed(0)}px`;
    box.appendChild(el); setTimeout(() => el.remove(), d * 1000 + 200);
  }
  function sew(){
    const p = box.parentElement.querySelector('.plate'); if (!p || !p.offsetWidth || p.querySelector('.sewrun')) return;
    const s = document.createElement('div'); s.className = 'sewrun'; s.innerHTML = '<i></i><svg viewBox="0 0 26 14"><path class="nb" d="M2 2L24 12"/></svg>';
    p.appendChild(s); setTimeout(() => s.remove(), 3800);
  }
  function loop(){
    if (ui.motion && shell.page === 'dlg' && !dlg.map && !document.hidden && !document.querySelector('.boot')){ spawn(); if (Math.random() < .06) sew(); }
    timer = setTimeout(loop, 550 + Math.random() * 500);
  }
  $effect(() => { loop(); return () => clearTimeout(timer); });
  $effect(() => { if (!ui.motion) box?.querySelectorAll('.fo').forEach(e => e.remove()); });
</script>

<div class="mbg" bind:this={box} aria-hidden="true"><i class="mist m1"></i><i class="mist m2"></i><i class="mist m3"></i></div>

<style>
  .mbg{position:absolute;inset:0;z-index:0;pointer-events:none;overflow:hidden}
  .mbg>i{position:absolute;display:block}
  .mist{border-radius:50%}
  .m1{left:-12%;bottom:-34%;width:52%;height:84%;background:radial-gradient(closest-side,rgba(var(--acc-rgb),.13),transparent)}
  .m2{right:-10%;top:-30%;width:46%;height:76%;background:radial-gradient(closest-side,rgba(var(--acc-rgb),.1),transparent)}
  .m3{left:58%;top:28%;width:40%;height:52%;background:radial-gradient(closest-side,color-mix(in srgb,var(--plate) 70%,transparent),transparent)}
  :global(.motion) .mist{animation:mistB 18s ease-in-out infinite alternate}
  :global(.motion) .m2{animation-duration:23s;animation-delay:-6s}
  :global(.motion) .m3{animation-duration:15s;animation-delay:-3s}
  @keyframes mistB{to{transform:translate(4%,-3%) scale(1.12);opacity:.7}}
  .mbg :global(.fo){position:absolute;display:block;overflow:visible;pointer-events:none;opacity:0;animation:foLife var(--d) ease-in-out forwards}
  @keyframes foLife{12%{opacity:var(--o)}50%{transform:translate(calc(var(--dx) * -.6),calc(var(--dy) * .5)) rotate(calc(var(--r) * .45))}
    80%{opacity:calc(var(--o) * .7)}100%{opacity:0;transform:translate(var(--dx),var(--dy)) rotate(var(--r))}}
  .mbg :global(.fo.x){color:var(--stitch);--xw:1.1px;background:
    linear-gradient(45deg,transparent calc(50% - var(--xw)),currentColor calc(50% - var(--xw)) calc(50% + var(--xw)),transparent calc(50% + var(--xw))),
    linear-gradient(-45deg,transparent calc(50% - var(--xw)),currentColor calc(50% - var(--xw)) calc(50% + var(--xw)),transparent calc(50% + var(--xw)))}
  .mbg :global(.fo.x.p){color:var(--peri)}
  .mbg :global(.fo.x.a){color:var(--acc)}
  .mbg :global(.fo.cd){display:flex;align-items:center;gap:7px;padding:6px 10px 7px;background:var(--plate);box-shadow:0 0 0 1px var(--line),0 8px 20px var(--sh);
    font:500 12px/1 var(--f-zhs);color:var(--fg2);white-space:nowrap}
  .mbg :global(.fo.cd b){font:700 8.5px/1 var(--f-mono);letter-spacing:.1em;color:var(--acc-hi)}
</style>
