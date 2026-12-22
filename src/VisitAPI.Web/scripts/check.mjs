import fs from 'node:fs';
import path from 'node:path';
import { compile, compileModule } from 'svelte/compiler';

const files = [], walk = p => fs.statSync(p).isDirectory() ? fs.readdirSync(p).forEach(n => walk(path.join(p, n))) : files.push(p);
(process.argv.slice(2).length ? process.argv.slice(2) : ['src']).forEach(walk);
let bad = 0;
for (const f of files.filter(f => /\.(svelte|js)$/.test(f))){
  const src = fs.readFileSync(f, 'utf8');
  try {
    const r = f.endsWith('.svelte') ? compile(src, {filename:f}) : compileModule(src, {filename:f});
    r.warnings.forEach(w => console.log(`warn  ${f}:${w.start?.line ?? '?'}  ${w.message.split('\n')[0]}`));
  } catch (e){ bad++; console.log(`ERROR ${f}:${e.start?.line ?? e.loc?.line ?? '?'}  ${String(e.message).split('\n')[0]}`); }
}
console.log(bad ? `${bad} file(s) with errors` : `ok: ${files.length} file(s)`);
process.exit(bad ? 1 : 0);
