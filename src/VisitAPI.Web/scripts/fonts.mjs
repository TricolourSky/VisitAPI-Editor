import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import subsetFont from 'subset-font';

const here = path.dirname(fileURLToPath(import.meta.url));
const web = path.resolve(here, '..'), src = path.join(web, 'src'), out = path.join(src, 'fonts');
const cache = path.resolve(web, '../../.work/fonts-src');
const BASE = 'https://github.com/google/fonts/raw/main/ofl/';
const FILES = {'BodoniModa.ttf':'bodonimoda/BodoniModa%5Bopsz,wght%5D.ttf', 'BodoniModa-Italic.ttf':'bodonimoda/BodoniModa-Italic%5Bopsz,wght%5D.ttf',
  'NotoSerifSC.ttf':'notoserifsc/NotoSerifSC%5Bwght%5D.ttf', 'Archivo.ttf':'archivo/Archivo%5Bwdth,wght%5D.ttf', 'JetBrainsMono.ttf':'jetbrainsmono/JetBrainsMono%5Bwght%5D.ttf'};

async function fetchTo(f, url){
  if (fs.existsSync(f)) return;
  fs.mkdirSync(cache, {recursive:true});
  const r = await fetch(url); if (!r.ok) throw new Error(path.basename(f) + ': ' + r.status);
  fs.writeFileSync(f, Buffer.from(await r.arrayBuffer()));
}
async function source(name){
  const f = path.join(cache, name);
  await fetchTo(f, BASE + FILES[name]);
  await fetchTo(path.join(cache, 'OFL-' + name.replace(/(-Italic)?\.ttf$/, '') + '.txt'), BASE + FILES[name].split('/')[0] + '/OFL.txt');
  return fs.readFileSync(f);
}
function uiHan(){
  const seen = new Set(), walk = d => fs.readdirSync(d, {withFileTypes:true}).forEach(e => {
    const p = path.join(d, e.name);
    if (e.isDirectory()) { if (e.name !== 'fonts') walk(p); }
    else if (/\.(svelte|js|json|css)$/.test(e.name)) for (const c of fs.readFileSync(p, 'utf8')) if (/[　-〿㐀-鿿＀-￯]/.test(c)) seen.add(c);
  });
  walk(src); return [...seen].join('');
}
function gb2312L1(){
  const dec = new TextDecoder('gb18030'), out = [];
  for (let r = 0xb0; r <= 0xd7; r++) for (let c = 0xa1; c <= 0xfe; c++) if (!(r === 0xd7 && c > 0xf9)) out.push(dec.decode(new Uint8Array([r, c])));
  return out.join('');
}
const LATIN = Array.from({length:95}, (_, i) => String.fromCharCode(32 + i)).join('') + ' ¡¢£¤¥§©«®°±²³·¹º»¿×÷ÀÁÂÄÇÈÉÊËÌÍÎÏÑÒÓÔÖÙÚÛÜßàáâäçèéêëìíîïñòóôöùúûüÿ'
  + '‐–—‘’‚“”„†‡•…‰′″‹›€№™←↑→↓↔↕↳⇄↺↻∞−⋮■□▣▪▫▲▶▸▼▾◆◇○●◎✓✔✕✗✦★☆♪⚠';
const CJK_PUNCT = '　、。〃〈〉《》「」『』【】〔〕〖〗〜・﹏！＂＃＄％＆＇（）＊＋，－．／：；＜＝＞？＠［＼］＾＿｀｛｜｝～￥…—·';

const jobs = [
  ['next-bodoni.woff2', 'BodoniModa.ttf', LATIN, {}],
  ['next-bodoni-italic.woff2', 'BodoniModa-Italic.ttf', LATIN, {}],
  ['next-archivo.woff2', 'Archivo.ttf', LATIN, {variationAxes:{wdth:100, wght:{min:400, max:800}}}],
  ['next-mono.woff2', 'JetBrainsMono.ttf', LATIN, {variationAxes:{wght:{min:400, max:700}}}],
  ['next-serif-sc.woff2', 'NotoSerifSC.ttf', null, {variationAxes:{wght:{min:500, max:600}}}]];

fs.mkdirSync(out, {recursive:true});
const han = [...new Set(uiHan() + gb2312L1() + CJK_PUNCT + LATIN)].join('');
for (const [file, from, text, opt] of jobs){
  const buf = await subsetFont(await source(from), text || han, {targetFormat:'woff2', ...opt});
  fs.writeFileSync(path.join(out, file), buf);
  console.log(file.padEnd(26), (buf.length / 1024).toFixed(0).padStart(5), 'KB', text ? '' : `(${[...han].length} characters)`);
}
fs.writeFileSync(path.join(out, 'LICENSES.txt'), ['Bodoni Moda', 'Noto Serif SC', 'Archivo', 'JetBrains Mono'].map(n =>
  `== ${n} ==\n` + fs.readFileSync(path.join(cache, `OFL-${n.replace(/ /g, '')}.txt`), 'utf8')).join('\n\n'));
