import fs from 'node:fs';
import path from 'node:path';
import { defineConfig } from 'vite';
import { svelte } from '@sveltejs/vite-plugin-svelte';

const OUT = path.resolve(import.meta.dirname, '../VisitAPI.Server/wwwroot');
const sweep = () => ({
  name: 'next-sweep', apply: 'build',
  buildStart(){ for (const f of fs.readdirSync(OUT)) if (/^next[.-]/.test(f)) fs.rmSync(path.join(OUT, f)); }
});

function only(){
  const keep = (process.env.NEXT_ONLY || '').split(',').map(s => s.trim()).filter(Boolean);
  return {
    name: 'next-only',
    transform(code, id){
      if (!keep.length || !/[\\/]src[\\/]pages[\\/]index\.js$/.test(id)) return null;
      return code.replace(/^(\s*)(\w+): \(\) => import\('[^']+'\),$/gm, (line, sp, k) => keep.includes(k) ? line : `${sp}${k}: () => import('../Todo.svelte'),`);
    }
  };
}

export default defineConfig({
  plugins: [sweep(), only(), svelte()],
  base: '/ui/',
  build: {
    outDir: OUT,
    emptyOutDir: false,
    assetsDir: '',
    assetsInlineLimit: 0,
    modulePreload: false,
    cssCodeSplit: false,
    rollupOptions: {
      input: 'next.html',
      output: {
        entryFileNames: 'next.js',
        chunkFileNames: 'next-[name].js',
        assetFileNames: a => (a.names || [a.name]).some(n => n && n.endsWith('.css')) ? 'next.css' : '[name][extname]'
      }
    }
  }
});
