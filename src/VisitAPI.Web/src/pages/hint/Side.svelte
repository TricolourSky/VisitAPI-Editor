<script>
  import Preview from './Preview.svelte';
  import When from './When.svelte';
  import Gate from './Gate.svelte';
  import Text from './Text.svelte';
  import Out from './Out.svelte';
  import { hs, remove } from './hint.svelte.js';
  import { pad2 } from '../../lib/pages.js';
  import { t } from './copy.js';

  const cur = $derived(hs.cur), no = $derived(cur ? hs.rows.findIndex(r => r.b._k === cur.b._k) + 1 : 0);
</script>

<aside class="hn-side" aria-label={t('hnNote')}>
  {#if hs.why}<p class="hn-say bad" data-why>✖ {hs.why}</p>{/if}
  {#if cur}
    {#key cur.b._k}
      <div class="hn-sh"><b>{pad2(no)}</b><div><h3>{t('hnNote')}</h3><small>{t('hnNoteOf', pad2(no), pad2(hs.rows.length))}</small></div></div>
      <Preview h={cur.b.hint} />
      <When h={cur.b.hint} />
      <Gate h={cur.b.hint} />
      <Text h={cur.b.hint} />
      <Out b={cur.b} />
      <button class="hn-del" type="button" data-act="del" onclick={() => remove(cur, t('hnDelAsk', cur.b.hint.title.trim() || t('hnNoTitle')))}>{t('hnDel')}</button>
    {/key}
  {:else}
    <div class="hn-none"><b>{t('hnNone')}</b><span>{t('hnNoneD')}</span></div>
  {/if}
</aside>

<style>
  .hn-side{min-height:0;overflow:auto;padding:0 24px 30px;border-left:1px solid var(--line2);background:color-mix(in srgb,var(--plate) 74%,transparent)}
  .hn-sh{display:flex;align-items:flex-end;gap:12px;padding:20px 0 4px}
  .hn-sh>b{font:italic 400 50px/.8 var(--f-serif);color:var(--navy)}
  .hn-sh h3{margin:0;font:600 19px/1.2 var(--f-zhs);letter-spacing:.24em;color:var(--fg)}
  :global(:root:lang(en)) .hn-sh h3{letter-spacing:.12em}
  .hn-sh small{display:block;margin-top:6px;font:600 8.5px/1 var(--f-mono);letter-spacing:.2em;color:var(--fg3)}
  .hn-none{display:grid;justify-items:center;gap:12px;margin:30px 0;padding:36px 16px;text-align:center;outline:1px dashed var(--line3);outline-offset:-1px}
  .hn-none b{font:600 15px/1.3 var(--f-zhs);letter-spacing:.2em;color:var(--fg2)}
  .hn-none span{font:12.5px/1.6 var(--f-zh);color:var(--fg3)}
  .hn-del{margin-top:22px;height:34px;padding:0 14px;box-shadow:inset 0 0 0 1px color-mix(in srgb,var(--bad) 55%,transparent);font:600 12.5px/1 var(--f-zh);color:var(--bad)}
  .hn-del:hover{background:color-mix(in srgb,var(--bad) 10%,transparent)}

  .hn-side :global(.hn-h){display:flex;align-items:center;gap:8px;margin:22px 0 10px;font:700 13px/1 var(--f-zh);letter-spacing:.1em;color:var(--fg)}
  .hn-side :global(.hn-h>i){display:grid;place-items:center;width:18px;height:18px;background:var(--tag);color:var(--tag-ink);font:700 9.5px/1 var(--f-mono);font-style:normal;letter-spacing:0}
  .hn-side :global(.hn-h small){font:600 8px/1 var(--f-mono);letter-spacing:.22em;color:var(--fg3)}
  .hn-side :global(.hn-f){display:grid;grid-template-columns:88px minmax(0,1fr);align-items:center;gap:10px;margin-top:9px}
  .hn-side :global(.hn-f.top){align-items:start}
  .hn-side :global(.hn-f>i){font:12px/1.3 var(--f-zh);font-style:normal;color:var(--fg2)}
  .hn-side :global(.hn-f.top>i){padding-top:7px}
  .hn-side :global(.hn-f>i.red){color:var(--bad)}
  .hn-side :global(.hn-inp){display:block;width:100%;min-width:0;height:30px;padding:0 9px;background:var(--paper);border:1px solid var(--line2);color:var(--fg);font:12.5px/1 var(--f-ui);outline:none}
  .hn-side :global(textarea.hn-inp){height:auto;min-height:58px;padding:6px 9px;line-height:1.6;resize:vertical}
  .hn-side :global(.hn-inp.mono){font:500 11.5px/1 var(--f-mono)}
  .hn-side :global(.hn-inp::placeholder){color:var(--fg3);opacity:.6}
  .hn-side :global(.hn-inp:focus){border-color:var(--acc)}
  .hn-side :global(.hn-inp.bad){border-color:var(--bad)}
  .hn-side :global(.hn-inp:disabled){opacity:.55}
  .hn-side :global(.hn-inp option){background:var(--plate);color:var(--fg)}
  .hn-side :global(.hn-chips){display:flex;flex-wrap:wrap;gap:5px}
  .hn-side :global(.hn-chips.bad){outline:1px solid var(--bad);outline-offset:3px}
  .hn-side :global(.hn-chips button){display:inline-flex;align-items:center;gap:6px;height:26px;padding:0 9px;box-shadow:0 0 0 1px var(--line2);font:600 12px/1 var(--f-zh);color:var(--fg2);white-space:nowrap}
  .hn-side :global(.hn-chips button small){font:500 8.5px/1 var(--f-mono);color:var(--fg3)}
  .hn-side :global(.hn-chips button:hover){color:var(--fg);box-shadow:0 0 0 1px var(--line3)}
  .hn-side :global(.hn-chips button[aria-pressed="true"]){background:var(--acc-fill);color:var(--acc-ink);box-shadow:none}
  .hn-side :global(.hn-chips button[aria-pressed="true"] small){color:color-mix(in srgb,var(--acc-ink) 75%,transparent)}
  .hn-side :global(.hn-chips button.x:not([aria-pressed="true"])){box-shadow:0 0 0 1px var(--warn)}
  .hn-side :global(.hn-chips button.more){box-shadow:none;padding:0 4px;font-weight:500;color:var(--fg3);border-bottom:1px dashed var(--line3)}
  .hn-side :global(.hn-chips button.more:hover){color:var(--acc-hi);border-color:var(--acc)}
  .hn-side :global(.hn-note){margin:6px 0 0;font:11px/1.55 var(--f-zh);color:var(--fg3)}
  .hn-side :global(.hn-note.red){color:var(--bad)}
  .hn-side :global(.hn-lnk){display:inline-flex;align-items:center;margin-top:8px;padding:5px 0;font:600 12px/1 var(--f-zh);color:var(--fg);border-bottom:1px solid var(--line3)}
  .hn-side :global(.hn-lnk:hover){color:var(--acc-hi);border-color:var(--acc)}
  .hn-side :global(.hn-tog){display:inline-flex;align-items:center;gap:7px;height:28px;padding:0 10px;box-shadow:0 0 0 1px var(--line2);font:600 12px/1 var(--f-zh);color:var(--fg2)}
  .hn-side :global(.hn-tog::before){content:"";width:9px;height:9px;box-shadow:inset 0 0 0 1px var(--line3)}
  .hn-side :global(.hn-tog[aria-pressed="true"]){color:var(--fg)}
  .hn-side :global(.hn-tog[aria-pressed="true"]::before){background:var(--acc);box-shadow:none}
  .hn-side>.hn-say{margin-top:16px}
  .hn-side :global(.hn-say){margin:12px 0 0;padding:7px 9px;border-left:2px solid var(--ok);background:color-mix(in srgb,var(--ok) 8%,transparent);font:12px/1.6 var(--f-zh);color:var(--fg2);overflow-wrap:anywhere}
  .hn-side :global(.hn-say.warn){border-left-color:var(--warn);background:color-mix(in srgb,var(--warn) 9%,transparent)}
  .hn-side :global(.hn-say.bad){border-left-color:var(--bad);background:color-mix(in srgb,var(--bad) 8%,transparent);color:var(--bad)}
  @media (max-width:1180px){.hn-side{border-left:0;border-top:1px solid var(--line2);overflow:visible}}
</style>
