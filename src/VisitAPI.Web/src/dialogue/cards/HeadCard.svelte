<script>
  import QuestPick from './QuestPick.svelte';
  import { dlg } from '../../lib/dialogue.svelte.js';
  import { ensureHead, setHead, dropHead, addWhen, condText, parseConds, tabDead } from '../../lib/dlgedit.js';
  import { isEmptyNode, hasNode } from '../../lib/trig.js';
  import { t } from '../copy.js';

  const doc = $derived(dlg.doc);
  let tabPend = $state(false), bad = $state({});
  const ids = new WeakMap(); let nid = 0;
  const idOf = w => ids.get(w) ?? (ids.set(w, ++nid), nid);
  function move(i, j){
    [doc.when[i], doc.when[j]] = [doc.when[j], doc.when[i]];
    const a = doc.headRaw.find(h => h.k === 'when' && h.i === i), b = doc.headRaw.find(h => h.k === 'when' && h.i === j);
    if (a && b) [a.raw, b.raw] = [b.raw, a.raw];
  }
  function cond(w, v){ const c = parseConds(v); bad[idOf(w)] = !c; if (c) w.conds = c; }
  const hollow = id => hasNode(doc, id) && isEmptyNode(doc.nodes[id]);
  function tabOn(q){ doc.tab = q; doc.tabS = doc.tabS?.length ? doc.tabS : [4]; ensureHead(doc, 'tab'); tabPend = false; }
  function tabToggle(x){ const L = doc.tabS || (doc.tabS = []), at = L.indexOf(x); if (at < 0) L.push(x); else if (L.length > 1) L.splice(at, 1); L.sort((a, b) => a - b); }
</script>

{#snippet nodes(cur, on, none)}
  <select class="inp" onchange={e => on(e.currentTarget.value)}>
    {#if none}<option value="" selected={!cur}>{none}</option>{/if}
    {#if cur && !hasNode(doc, cur)}<option value={cur} selected>⚠ {cur}</option>{/if}
    {#each doc.order as id (id)}<option value={id} selected={id === cur}>{id}</option>{/each}
  </select>
{/snippet}

{#snippet gone(id)}{#if id && !hasNode(doc, id)}<p class="say bad">✖ {t('h_gone', id)}</p>{:else if id && hollow(id)}<p class="say bad">✖ {t('h_empty', id)}</p>{/if}{/snippet}

<h4 class="sh-h4">{doc.addon ? t('h_start_addon', doc.name || doc.trader) : t('h_start')}</h4>
<div class="qrow">{@render nodes(doc.start, v => setHead(doc, 'start', v))}{#if doc.start !== dlg.cur}<button class="lnk" type="button" onclick={() => setHead(doc, 'start', dlg.cur)}>{t('h_here', dlg.cur)}</button>{/if}</div>
{@render gone(doc.start)}
<p class="sh-note">{doc.addon ? t('h_start_addon_d', doc.name || doc.trader) : t('h_start_d')}</p>

<h4 class="sh-h4">{t('h_first')}</h4>
<div class="qrow">{@render nodes(doc.first, v => setHead(doc, 'first', v), t('h_none'))}{#if doc.first !== dlg.cur}<button class="lnk" type="button" onclick={() => setHead(doc, 'first', dlg.cur)}>{t('h_here', dlg.cur)}</button>{/if}</div>
{@render gone(doc.first)}
<p class="sh-note">{t('h_first_d')}</p>

<h4 class="sh-h4">{t('h_when')}</h4>
{#each doc.when as w, i (w)}
  <div class="wrow">
    <input class="inp" class:bad={bad[idOf(w)]} value={condText(w)} oninput={e => cond(w, e.currentTarget.value)} placeholder="level>=4" spellcheck="false" />
    <span class="arw">→</span>{@render nodes(w.node, v => { w.node = v; })}
    <button class="ib2" type="button" title={t('h_up')} aria-label={t('h_up')} disabled={!i} onclick={() => move(i, i - 1)}>↑</button>
    <button class="ib2" type="button" title={t('h_down')} aria-label={t('h_down')} disabled={i === doc.when.length - 1} onclick={() => move(i, i + 1)}>↓</button>
    <button class="ib2 del" type="button" title={t('h_del')} aria-label={t('h_del')} onclick={() => dropHead(doc, 'when', i)}>✕</button>
  </div>
  {@render gone(w.node)}
{/each}
<button class="oc-add" type="button" onclick={() => addWhen(doc, dlg.cur)}>{t('h_when_add')}</button>
<p class="sh-note">{t('h_when_d')}</p>

<h4 class="sh-h4">{t('h_tab')}</h4>
<div class="sw2">
  <button type="button" aria-pressed={!doc.tab && !tabPend} onclick={() => { doc.tab = null; doc.tabS = []; tabPend = false; }}>{t('h_tab_off')}</button>
  <button type="button" aria-pressed={!!doc.tab || tabPend} onclick={() => { if (!doc.tab) tabPend = true; }}>{t('h_tab_on')}</button>
</div>
{#if tabPend}<div class="fld"><QuestPick onpick={tabOn} /></div>
{:else if doc.tab}
  <div class="fld"><QuestPick value={doc.tab} onpick={q => { doc.tab = q; }} /></div>
  <div class="fld"><i>{t('h_tab_st')}</i><div class="sw2">{#each [0, 1, 2, 3, 4, 5] as x}<button type="button" aria-pressed={(doc.tabS || []).includes(x)} onclick={() => tabToggle(x)}>{t('st' + x)}</button>{/each}</div></div>
  {#if tabDead(doc)}<p class="say bad">✖ {t('h_tab_dead')}</p>{/if}
{/if}
<p class="sh-note">{t('h_tab_d')}</p>

<h4 class="sh-h4">{t('h_head')}</h4>
{#each ['scene', 'actor'] as k}<label class="fld"><i>{k}</i><input class="inp" value={doc[k] || ''} onchange={e => setHead(doc, k, e.currentTarget.value.trim())} spellcheck="false" /></label>{/each}
<p class="sh-note">{t('h_head_d')}</p>

<style>
  .wrow{display:grid;grid-template-columns:minmax(0,1.1fr) auto minmax(0,1fr) 24px 24px 24px;align-items:center;gap:5px;margin-top:8px}
  .arw{color:var(--fg3);font:12px/1 var(--f-mono)}
</style>
