<script>
  import { post } from '../lib/api.js';
  import { dlg } from '../lib/dialogue.svelte.js';
  import { docJson } from '../lib/dlgedit.js';
  import { esc } from '../lib/dlg.js';
  import { toast } from '../lib/shell.svelte.js';
  import { t } from './copy.js';

  let { close } = $props();
  let text = $state('…'), code = $state(), seq = 0;
  /* 4.1.6 的预览：转换会写进 .dlg 的，就是后台转好的那一份（convert.dlg，和同步工具的转换器一字不差），照它显示，不再请后台照模型写一遍 */
  const pre = $derived(dlg.conv?.rep?.dlg ?? null);
  $effect(() => {
    dlg.snap; const me = ++seq;
    if (pre != null){ text = pre; return; }
    const h = setTimeout(() => post('/api/dlg/render', docJson(dlg.doc))
      .then(d => { if (me === seq) text = d.text; }, e => { if (me === seq) text = String(e.message); }), 250);
    return () => clearTimeout(h);
  });
  const lines = $derived(text.split('\n'));
  const span = $derived.by(() => {
    const a = lines.findIndex(l => l === '<' + dlg.cur + '>' || l.startsWith('<' + dlg.cur + '> '));
    let b = a;
    if (a >= 0) while (b + 1 < lines.length && lines[b + 1].trim() !== '') b++;
    return [a, b];
  });
  $effect(() => { span; const c = code?.querySelector('.l.cur'); if (c) code.scrollTop = Math.max(0, c.offsetTop - code.clientHeight / 3); });
  const hex = s => s.replace(/\b([0-9a-f]{24})\b/g, '<span class="c-hex">$1</span>');
  function hl(l){
    let m;
    if (/^\s*#/.test(l)) return `<span class="c-dim">${esc(l)}</span>`;
    if ((m = l.match(/^(trader|start|quest|first|when|tab|scene|actor)(\s.*)$/))) return `<span class="c-k">${m[1]}</span>` + hex(esc(m[2]));
    if ((m = l.match(/^(raid|hideout)(\s.*)$/))) return `<span class="c-k">${m[1]}</span>` + hex(esc(m[2]).replace(/"([^"]*)"/g, '<span class="c-str">"$1"</span>'));
    if ((m = l.match(/^<([^>]+)>(.*)$/))) return `<span class="c-id">&lt;${esc(m[1])}&gt;</span><span class="c-dim">${esc(m[2])}</span>`;
    const p = l.indexOf('  '), body = p < 0 ? l : l.slice(0, p), mods = p < 0 ? '' : l.slice(p);
    const tail = mods ? `<span class="c-act">${hex(esc(mods))}</span>` : '';
    if (body.startsWith('>')) return `<span class="c-nar">${esc(body)}</span>` + tail;
    if (body.startsWith('-')) return `<span class="c-k">-</span>${esc(body.slice(1))}` + tail;
    return esc(body) + tail;
  }
  async function copy(){
    try { await navigator.clipboard.writeText(text); toast(t('tCopied'), 'ok'); }
    catch (e){ const r = document.createRange(); r.selectNodeContents(code); getSelection().removeAllRanges(); getSelection().addRange(r); toast(t('tCopyFail')); }
  }
</script>

<aside class="drawer" aria-label={t('src')}>
  <div class="dw-h"><span class="k">SOURCE</span><span class="dw-file">{dlg.path || dlg.conv?.name || ''}</span>
    <button type="button" onclick={copy}>{t('copy')}</button><button type="button" onclick={close}>{t('close')}</button></div>
  <div class="dw-note">{t(pre != null ? 'cv_src_note' : 'srcNote')}{#if dlg.doc.warn.length} · {t('st_warn', dlg.doc.warn.length)}{/if}</div>
  <pre class="code" bind:this={code}>{#each lines as l, i}<span class="l" class:cur={span[0] >= 0 && i >= span[0] && i <= span[1]}>{@html hl(l) || ' '}</span>{/each}</pre>
</aside>

<style>
  .drawer{position:absolute;z-index:9;top:0;right:0;bottom:0;width:min(640px,100%);display:grid;grid-template-rows:34px auto minmax(0,1fr);
    background:var(--plate);box-shadow:0 0 0 1px var(--line2),-30px 0 60px var(--sh)}
  :global(.motion) .drawer{animation:dwIn .45s var(--ease) both}
  @keyframes dwIn{from{transform:translateX(104%)}}
  .dw-h{display:flex;align-items:center;gap:12px;padding-right:12px;background:var(--tag);color:var(--tag-ink)}
  .dw-h .k{align-self:stretch;display:flex;align-items:center;padding:0 10px;background:var(--acc-fill);color:var(--acc-ink);font:700 8.5px/1 var(--f-mono);letter-spacing:.22em}
  .dw-file{flex:1;min-width:0;font:500 11px/1 var(--f-mono);opacity:.75;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
  .dw-h button{font:600 12px/1 var(--f-zh);opacity:.8;padding:4px 2px}
  .dw-h button:hover{opacity:1}
  .dw-note{padding:9px 14px;font:11.5px/1.4 var(--f-zh);color:var(--fg3);border-bottom:1px solid var(--line)}
  .code{position:relative;margin:0;overflow:auto;padding:10px 0 40px;font:12px/1.7 var(--f-mono);counter-reset:ln;color:var(--fg)}
  .l{display:block;position:relative;padding:0 14px 0 54px;white-space:pre-wrap;word-break:break-all}
  .l::before{counter-increment:ln;content:counter(ln);position:absolute;left:0;width:38px;text-align:right;color:var(--fg3);opacity:.7}
  .l.cur{background:rgba(var(--acc-rgb),.09);box-shadow:inset 2px 0 0 var(--acc)}
  .code :global(.c-k){color:var(--acc-hi)}
  .code :global(.c-id){color:var(--acc-hi);font-weight:700}
  .code :global(.c-dim){color:var(--fg3)}
  .code :global(.c-nar){color:var(--fg2);font-style:italic}
  .code :global(.c-act){color:var(--warn)}
  .code :global(.c-str){color:var(--ok)}
  .code :global(.c-hex){color:var(--fg3)}
</style>
