<script>
  import { need } from './hint.svelte.js';
  import { LANGS, has, renameTr } from './rules.js';
  import { ui } from '../../lib/prefs.svelte.js';
  import { t } from './copy.js';

  let { h } = $props();
  const quote = s => String(s || '').includes('"');
  const used = $derived(Object.keys(h.tr)), free = $derived(LANGS.filter(l => !has(used, l)));
  const body = $derived(String(h.text || '').trim());
</script>

<h4 class="hn-h"><i>3</i>{t('hnText')}{#if ui.lang === 'zh'}<small>TEXT</small>{/if}</h4>
<div class="hn-f top"><i class:red={need(h, 'title')}>{t('hnTitle')}</i>
  <div><input class="hn-inp" class:bad={need(h, 'title') || quote(h.title)} data-f="title" value={h.title} oninput={e => { h.title = e.currentTarget.value; }} aria-label={t('hnTitle')} />
    {#if quote(h.title) || quote(h.text)}<p class="hn-note red" data-warn="quote">{t('hnQuote')}</p>{/if}</div>
</div>
<div class="hn-f top"><i>{t('hnBody')}</i>
  <textarea class="hn-inp" class:bad={quote(h.text)} data-f="text" value={h.text} oninput={e => { h.text = e.currentTarget.value; }} placeholder={t('hnBodyPh')} aria-label={t('hnBody')}></textarea>
</div>
<div class="hn-trh"><b>{t('hnTr')}</b><span>{t('hnTrD')}</span></div>
{#each used as l (l)}
  <div class="hn-tr" data-tr={l}>
    <select class="hn-inp mono" aria-label={t('hnTr')} onchange={e => renameTr(h, l, e.currentTarget.value)}>{#each [l, ...free] as c (c)}<option value={c} selected={c === l}>{c}</option>{/each}</select>
    <input class="hn-inp" data-f="tr-title" value={h.tr[l]?.title ?? ''} oninput={e => { h.tr[l].title = e.currentTarget.value; }} placeholder={h.title} aria-label={t('hnTitle') + ' · ' + l} />
    <button type="button" title={t('hnTrDel')} aria-label={t('hnTrDel')} onclick={() => { delete h.tr[l]; }}>✕</button>
    <textarea class="hn-inp" data-f="tr-text" disabled={!body} value={h.tr[l]?.text ?? ''} oninput={e => { h.tr[l].text = e.currentTarget.value; }} placeholder={body || t('hnTrNoBody')} aria-label={t('hnBody') + ' · ' + l}></textarea>
  </div>
{/each}
{#if free.length}<button class="hn-lnk" type="button" data-act="tr-add" onclick={() => { h.tr[free[0]] = {title:'', text:''}; }}>{t('hnTrAdd')}</button>{/if}

<style>
  .hn-trh{display:flex;align-items:baseline;gap:10px;margin-top:16px;padding-top:12px;border-top:1px dashed var(--line3)}
  .hn-trh b{flex:none;font:600 12px/1.3 var(--f-zh);color:var(--fg)}
  .hn-trh span{font:11px/1.5 var(--f-zh);color:var(--fg3)}
  .hn-tr{display:grid;grid-template-columns:72px minmax(0,1fr) 30px;gap:6px;margin-top:8px}
  .hn-tr textarea{grid-column:2/4;min-height:44px}
  .hn-tr button{height:30px;box-shadow:inset 0 0 0 1px var(--line2);font:600 11px/1 var(--f-ui);color:var(--fg3)}
  .hn-tr button:hover{color:var(--bad);box-shadow:inset 0 0 0 1px var(--bad)}
</style>
