export function drag(move, done){
  const up = ev => { removeEventListener('pointermove', move); removeEventListener('pointerup', up); done?.(ev); };
  addEventListener('pointermove', move); addEventListener('pointerup', up);
}
export function barDrag(e, page, sel, min, rest, set){
  if (e.button !== 0) return;
  e.preventDefault();
  const w0 = page.querySelector(sel).getBoundingClientRect().width, x0 = e.clientX, W = page.clientWidth;
  drag(ev => set(Math.max(min, Math.min(W - rest, w0 + ev.clientX - x0))));
}
export function panzoom(lim = {min:.25, max:1.8}){
  const V = $state({x:0, y:0, s:1, panning:false});
  return {
    V,
    down(e){
      if (e.button !== 0) return;
      e.preventDefault(); V.panning = true;
      const ox = e.clientX - V.x, oy = e.clientY - V.y;
      drag(ev => { V.x = ev.clientX - ox; V.y = ev.clientY - oy; }, () => { V.panning = false; });
    },
    wheel(e, box){
      e.preventDefault();
      const r = box.getBoundingClientRect(), mx = e.clientX - r.left, my = e.clientY - r.top;
      const ns = Math.min(lim.max, Math.max(lim.min, V.s * (e.deltaY < 0 ? 1.12 : 1 / 1.12)));
      V.x = mx - (mx - V.x) * (ns / V.s); V.y = my - (my - V.y) * (ns / V.s); V.s = ns;
    },
    fit(box, ext, pad = 24, floor = .3){
      if (!box || !ext) return;
      const r = box.getBoundingClientRect(); if (r.width < 60 || r.height < 60) return;
      const w = ext.x1 - ext.x0, h = ext.y1 - ext.y0;
      const s = Math.max(floor, Math.min(1, (r.width - pad * 2) / w, (r.height - pad * 2) / h));
      V.s = s; V.x = pad + Math.max(0, (r.width - pad * 2 - w * s) / 2) - ext.x0 * s; V.y = pad + Math.max(0, (r.height - pad * 2 - h * s) / 2) - ext.y0 * s;
    }
  };
}
