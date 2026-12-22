const CHARM = {
  bk:[30, 46, '<rect class="tb" x="12" y="6" width="6" height="9"/><rect class="b1" x="3" y="13" width="24" height="30" rx="4"/><rect class="b2" x="3" y="26.5" width="24" height="3.5"/>'
    + '<path class="bx" d="M9 16.5h12v8H9zM9 16.5l12 8M21 16.5l-12 8"/><rect class="b3" x="8" y="37" width="14" height="2.6" rx="1.3"/>'],
  x:[34, 44, '<circle class="rg" cx="17" cy="10.5" r="2.6"/><g transform="translate(17 27)"><path class="xs0" d="M-11 -11 11 11M11 -11-11 11"/>'
    + '<path class="xs1" d="M-11 -11 11 11M11 -11-11 11"/><path class="xs2" d="M-9 -10.5-5 -6.5"/></g>'],
  v:[30, 48, '<path class="tg" d="M8 13 15 8l7 5v32H8z"/><circle class="te" cx="15" cy="14" r="2"/><path class="tv" d="M10.6 21 15 31.5 19.4 21"/><path class="tc" d="M10 37.5h10M10 40h7M10 42.5h9"/>'],
  pk:[30, 42, '<rect class="pk0" x="3" y="9" width="24" height="30" rx="2"/><path class="pk2" d="M6 21v14.5h18V21"/><path class="pk1" d="M3 9h24v8l-12 4.5L3 17z"/><circle cx="15" cy="17.5" r="1.5" fill="#fff"/>']
};
export function charmHTML(k, x, y, L, i){
  const [w0, h0, s] = CHARM[k], w = w0 * 1.2, h = h0 * 1.2;
  return `<div class="chm" style="left:${x.toFixed(0)}px;top:${y}px;--L:${L}px;--cw:${w}px;--sw:${(2.4 + L / 45).toFixed(2)}s;--sd:${(-i * 1.3).toFixed(1)}s"><div class="chj">`
    + `<i class="chn"></i><svg class="chs ${k}" viewBox="0 0 ${w0} ${h0}" width="${w}" height="${h}"><circle class="rg" cx="${w0 / 2}" cy="4" r="3.4"/>${s}</svg>`
    + `<i class="glt" style="left:${(w * .3).toFixed(0)}px;top:${(L + h * .3).toFixed(0)}px;--tw:${(8 + i * 1.7).toFixed(1)}s;--td:${(-2 - i * 3.1).toFixed(1)}s"></i></div></div>`;
}
