<script>
  import { untrack } from 'svelte';
  import { api } from '../lib/api.js';
  import { dlg, openFile } from '../lib/dialogue.svelte.js';
  import { cv, importPick } from '../lib/convert.svelte.js';
  import { PK, plateOf, openCard, closeCard } from '../shared/pack/pack.svelte.js';
  import { t } from '../lib/i18n.js';
  import { t as td } from './copy.js';
  import { pt } from '../shared/pack/copy.js';

  let list = $state(null), err = $state(''), unset = $state(false);
  const join = (d, x) => d ? d + '/' + x : x;
  const go = dir => { err = ''; api('/api/list?dir=' + encodeURIComponent(dir)).then(d => { list = d; }, e => { err = e.message; }); };
  const refresh = () => api('/api/workspace').then(w => { dlg.ws = w; unset = !w.ok; list = null; if (w.ok) go(''); }, e => { err = e.message; });
  $effect(() => { PK.gen; untrack(refresh); });
  $effect(() => { untrack(() => { if (PK.open === 'pack') closeCard(); }); });
  const pick = name => openFile(join(list.dir, name)).catch(e => { err = e.message; });
  const pk = $derived(plateOf('pack'));
  const sub = $derived(list ? ['packs', pk.name || String(dlg.ws.root).split('\\').at(-2), 'scripts', ...(list.dir ? list.dir.split('/') : [])].join('\\') + '\\' : '');
  const full = $derived(list ? dlg.ws.root + (list.dir ? '\\' + list.dir.replace(/\//g, '\\') : '') : '');
</script>

<svelte:window onkeydown={e => { if (e.key === 'Escape') dlg.picking = false; }} />

<aside class="osheet" aria-label={t('m_open')}>
  <div class="sh-hd"><span class="k">OPEN</span><b>{t(unset ? 'm_root' : 'm_open')}</b><span class="sub"></span>
    <button class="sh-x" type="button" aria-label={t('close')} onclick={() => { dlg.picking = false; }}><svg viewBox="0 0 11 11" aria-hidden="true"><path d="M1.5 1.5l8 8M9.5 1.5l-8 8"/></svg></button></div>
  <div class="sh-body">
    <button class="packrow" type="button" data-act="pack" title={pk.path || null} onclick={() => openCard('pack')}>
      <svg class="fd" viewBox="0 0 16 16" aria-hidden="true"><path d="M2 3.5h4l1.5 2H14v7H2z"/></svg><small>{pk.small}</small><b class:none={!pk.wait && !pk.name}>{pk.wait ? '' : pk.name || pt('pk_none')}</b><em
        >{pt('pk_row_go')}<svg viewBox="0 0 12 12" aria-hidden="true"><path d="M3 4.5l3 3 3-3"/></svg></em></button>
    {#if unset}
      <p class="say">{t('root_hint')}</p>
    {:else if list}
      <p class="sub-path" title={full}>{sub}</p>
      <div class="flist">
        {#if list.dir}<button class="frow up" type="button" onclick={() => go(list.dir.split('/').slice(0, -1).join('/'))}>.. {t('up_dir')}</button>{/if}
        {#each list.dirs as d}<button class="frow dir" type="button" onclick={() => go(join(list.dir, d))}>▸ <span>{d}</span></button>{/each}
        {#each list.files as f}
          <button class="frow" class:on={join(list.dir, f.name) === dlg.path} type="button" onclick={() => pick(f.name)}>
            <span>{f.name}</span>{#if f.demo}<b class="demo">{t('demo_tag')}</b>{/if}<em>{(f.size / 1024).toFixed(1)} KB</em></button>
        {/each}
        {#if !list.files.length}<i class="none">{t('no_dlg')}</i>{/if}
      </div>
      <button class="cv-imp" type="button" data-cv="import" title={td('cv_import_d')} disabled={cv.busy} onclick={importPick}>
        <svg viewBox="0 0 16 16" aria-hidden="true"><path d="M8 1.5v8.5M4.5 6.5 8 10l3.5-3.5M2 11.5v3h12v-3"/></svg><span>{td('cv_import')}</span><em>4.1.6 → 5.0</em></button>
    {/if}
    {#if err}<p class="say bad">{err}</p>{/if}
    <p class="sh-note">{t('o_note')}</p>
  </div>
</aside>

<style>
  .osheet{position:absolute;z-index:8;right:30px;top:8px;width:420px;max-height:calc(100% - 20px);display:grid;grid-template-rows:auto minmax(0,1fr);background:var(--plate);
    box-shadow:0 0 0 1px var(--line2),0 26px 60px var(--sh)}
  :global(.motion) .osheet{animation:shIn .45s var(--ease) both}
  @keyframes shIn{from{opacity:0;transform:translateY(-10px)}}
  .sh-hd{display:flex;align-items:center;gap:10px;height:32px;padding-right:4px;background:var(--tag);color:var(--tag-ink);min-width:0}
  .sh-hd .k{align-self:stretch;display:flex;align-items:center;padding:0 10px;background:var(--acc-fill);color:var(--acc-ink);font:700 8.5px/1 var(--f-mono);letter-spacing:.22em}
  .sh-hd b{font:700 13px/1 var(--f-zh);letter-spacing:.08em;white-space:nowrap}
  .sh-hd .sub{flex:1}
  .sh-x{width:28px;height:28px;display:grid;place-items:center;opacity:.75}
  .sh-x:hover{opacity:1}
  .sh-x svg{width:11px;height:11px;stroke:currentColor;fill:none;stroke-width:1.4}
  .sh-body{overflow-y:auto;padding:12px 14px 14px}
  .packrow{display:flex;align-items:center;gap:9px;width:100%;height:42px;padding:0 10px 0 11px;background:var(--nametag);box-shadow:inset 0 0 0 1px var(--navy);
    color:var(--navy);text-align:left;white-space:nowrap;transition:box-shadow .2s,color .2s}
  .packrow:hover{box-shadow:inset 0 0 0 2px var(--acc);color:var(--acc-hi)}
  .packrow .fd{flex:none;width:16px;height:16px;fill:none;stroke:currentColor;stroke-width:1.4}
  .packrow small{flex:none;font:600 9.5px/1 var(--f-zh);letter-spacing:.18em;color:var(--fg2)}
  .packrow b{min-width:0;font:600 14px/1 var(--f-serif);letter-spacing:.1em;overflow:hidden;text-overflow:ellipsis}
  .packrow b.none{font:700 13px/1 var(--f-zh);letter-spacing:.08em;color:var(--warn)}
  .packrow em{margin-left:auto;flex:none;display:flex;align-items:center;gap:6px;font:700 11.5px/1 var(--f-zh);font-style:normal;letter-spacing:.06em}
  .packrow em svg{width:10px;height:10px;fill:none;stroke:currentColor;stroke-width:1.6}
  .sub-path{margin:7px 0 0;font:500 10.5px/1.4 var(--f-mono);color:var(--fg3);word-break:break-all}
  .flist{display:grid;gap:4px;margin-top:8px}
  .frow{display:flex;align-items:center;gap:8px;width:100%;min-height:34px;padding:6px 10px;text-align:left;background:var(--paper);box-shadow:0 0 0 1px var(--line2);font:500 12.5px/1.3 var(--f-mono);color:var(--fg)}
  .frow span{min-width:0;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
  .frow em{margin-left:auto;flex:none;font:500 10.5px/1 var(--f-mono);font-style:normal;color:var(--fg3)}
  .frow.dir,.frow.up{font-family:var(--f-zh);color:var(--fg2)}
  .frow:hover{box-shadow:0 0 0 1px var(--acc)}
  .frow.on{box-shadow:0 0 0 2px var(--acc)}
  .demo{flex:none;padding:2px 5px;background:var(--tag);color:var(--tag-ink);font:700 9px/1 var(--f-zh)}
  .none{display:block;padding:8px 2px;font:12px/1.5 var(--f-zh);font-style:normal;color:var(--fg3)}
  /* 「从 4.1.6 导入」：列表下面一条虚线的格子，和工作区里的剧本分开 */
  .cv-imp{display:flex;align-items:center;gap:9px;width:100%;min-height:36px;margin-top:10px;padding:6px 10px;text-align:left;border:1px dashed var(--line3);
    font:600 12.5px/1.3 var(--f-zh);color:var(--fg2);transition:color .2s,border-color .2s}
  .cv-imp:hover:not(:disabled){color:var(--acc-hi);border-color:var(--acc)}
  .cv-imp svg{flex:none;width:15px;height:15px;fill:none;stroke:currentColor;stroke-width:1.5}
  .cv-imp em{margin-left:auto;flex:none;font:600 9.5px/1 var(--f-mono);font-style:normal;letter-spacing:.08em;color:var(--fg3)}
  .say{margin:10px 0 0;padding:7px 9px;border-left:2px solid var(--warn);background:color-mix(in srgb,var(--warn) 9%,transparent);font:12px/1.55 var(--f-zh);color:var(--fg)}
  .say.bad{margin:10px 0 0;border-left-color:var(--bad);color:var(--bad)}
  .sh-note{margin:12px 0 0;font:11px/1.55 var(--f-zh);color:var(--fg3)}
  @media (max-width:860px){.osheet{left:8px;right:8px;width:auto}}
</style>
