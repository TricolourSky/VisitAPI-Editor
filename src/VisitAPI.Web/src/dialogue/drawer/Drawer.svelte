<script>
  import { untrack } from 'svelte';
  import { Q, qname, qtext, qtrader, qmap, isChap, traderMenu, mapMenu } from '../../shared/quest/index.js';
  import { M, ui, toggle, closeMenu } from '../../pages/quest/menu.svelte.js';
  import Menu from '../../pages/quest/Menu.svelte';
  import { shell } from '../../lib/shell.svelte.js';
  import { DW, dwq, dwStale, dwDone, dwCancel, dwFull, goNode, chapOf, steps, refsOf, setText } from './qdraw.svelte.js';
  import DwCard from './DwCard.svelte';
  import DwChap from './DwChap.svelte';
  import { t } from '../copy.js';

  let nm = $state();
  const q = $derived(dwq());
  const V = $derived.by(() => {
    if (!q) return null; Q.rev; Q.lang;
    const chap = isChap(q), c = chap ? null : chapOf(q._id);
    return {chap, c, k:c ? steps(c).indexOf(q._id) : -1, refs:refsOf(q._id),
      tabs:[['card', 'qd_t_card', 'TASK'], ...(chap ? [] : [['chap', 'qd_t_chap', 'CHAPTER']]), ['refs', 'qd_t_refs', 'LINKS']]};
  });
  $effect(() => { if (DW.id && (dwStale() || shell.page !== 'dlg')) dwDone(); });
  $effect(() => { if (DW.id) untrack(() => { closeMenu(); if (DW.mode === 'new') queueMicrotask(() => { nm?.focus(); nm?.select(); }); }); });
  const meta = fn => toggle('dw-meta', () => fn(ui('dw-meta'), q));
</script>

{#if q && V}
  <aside class="qdw" aria-label={t('qd_t_card')}>
    <i class="qd-stripe"></i>
    <div class="qd-hd">
      <div class="qd-top"><i>// QST · TASK DOSSIER</i><b class="tag acc">{t(DW.mode === 'new' ? 'qd_new' : 'qd_edit')}</b>
        <span class="qd-st" class:hot={Q.dirty}><u></u>{t(Q.dirty ? 'qd_unsaved' : 'qd_saved')} · {t('qd_linked', V.refs.length)}</span><span class="sp"></span>
        <code>ID …{q._id.slice(-6)}</code>
        <button class="qd-btn" type="button" title={t('qd_full_d')} onclick={dwFull}>{t('qd_full')}</button>
        <button class="qd-btn" type="button" aria-label={t('close')} onclick={dwDone}>✕</button></div>
      <input class="qd-nm" bind:this={nm} value={qtext(q, 'name')} placeholder={t('qd_name_ph')} spellcheck="false" aria-label={t('qd_name_ph')}
        oninput={e => setText(q, 'name', e.currentTarget.value)} />
      <div class="qd-meta">
        <button type="button" aria-expanded={M.at === 'dw-meta'} onclick={() => meta(traderMenu)}><small>TRADER · {t('qd_m_trader')}</small>{qtrader(q.traderId)}</button>
        <button type="button" onclick={() => meta(mapMenu)}><small>AREA · {t('qd_m_map')}</small>{qmap(q.location)}</button>
        {#if V.chap}<button type="button" disabled><small>CHAPTER · {t('qd_m_chap')}</small>{t('qd_is_chap')}</button>
        {:else}<button type="button" onclick={() => { DW.tab = 'chap'; }}><small>CHAPTER · {t('qd_m_chap')}</small>{V.c ? t('qd_step', qname(Q.db.quests[V.c]), V.k + 1) : t('qd_no_chap')}</button>{/if}
        <button type="button" onclick={() => { DW.tab = 'refs'; }}><small>LINKS · {t('qd_m_refs')}</small>{t('qd_refs_n', V.refs.length)}</button>
      </div>
      <Menu at="dw-meta" />
      <div class="qd-tabs" role="tablist">
        {#each V.tabs as [v, k, code]}<button type="button" role="tab" aria-selected={DW.tab === v} onclick={() => { DW.tab = v; }}>{t(k)}<s>{code}</s></button>{/each}
      </div>
    </div>
    <div class="qd-body">
      {#if DW.tab === 'chap' && !V.chap}<DwChap {q} c={V.c} />
      {:else if DW.tab === 'refs'}
        {#each V.refs as r}<button class="qd-ref" type="button" onclick={() => goNode(r.n)}><code>&lt;{r.n}&gt; #{r.i + 1}</code><span>{r.t}</span><em>{t(r.k)}</em></button>
        {:else}<p class="qd-note">{t('qd_r_none')}</p>{/each}
      {:else}<DwCard {q} c={V.c} />{/if}
    </div>
    <div class="qd-wm" aria-hidden="true">{DW.tab === 'chap' ? 'Chapter' : DW.tab === 'refs' ? 'Links' : 'Quest'}</div>
    <div class="qd-ft"><button class="qd-ok" type="button" onclick={dwDone}>{t('qd_ok')}</button><button class="qd-btn" type="button" onclick={dwCancel}>{t('qd_cancel')}</button>
      <span class="sp"></span><span class="qd-hint">{t('qd_foot')}</span></div>
  </aside>
{/if}

<style>
  .qdw{position:absolute;z-index:9;top:0;right:0;bottom:0;width:min(560px,100%);display:grid;grid-template-columns:minmax(0,1fr);grid-template-rows:auto minmax(0,1fr) auto;overflow:hidden;
    background:var(--plate);box-shadow:0 0 0 1px var(--line2),-30px 0 60px var(--sh)}
  :global(.motion) .qdw{animation:qdIn .45s var(--ease) both}
  @keyframes qdIn{from{transform:translateX(104%)}}
  .qd-stripe{position:absolute;left:0;top:0;bottom:0;width:4px;background:var(--acc);z-index:1}
  .qd-hd{position:relative;padding:12px 18px 0 24px;border-bottom:1px solid var(--line2)}
  .qd-top{display:flex;align-items:center;gap:10px;min-width:0;font:600 8.5px/1 var(--f-mono);letter-spacing:.2em;color:var(--fg3);white-space:nowrap}
  .qd-top i{min-width:0;font-style:normal;overflow:hidden;text-overflow:ellipsis}
  .sp{flex:1}
  .qd-top code{font:600 9px/1 var(--f-mono);letter-spacing:.06em}
  .qd-st{display:flex;align-items:center;gap:6px;font:500 11px/1 var(--f-zh);letter-spacing:.04em;color:var(--fg2)}
  .qd-st u{width:6px;height:6px;border-radius:50%;background:var(--ok)}
  .qd-st.hot u{background:var(--warn)}
  :global(.motion) .qd-st.hot u{animation:qdBlink 1.1s steps(2) infinite}
  @keyframes qdBlink{50%{opacity:0}}
  .qd-btn{height:26px;padding:0 9px;box-shadow:0 0 0 1px var(--line2);font:600 11.5px/1 var(--f-zh);letter-spacing:0;color:var(--fg2);transition:color .2s,box-shadow .2s}
  .qd-btn:hover{color:var(--acc-hi);box-shadow:0 0 0 1px var(--acc)}
  .qd-nm{display:block;width:100%;margin:14px 0 2px;padding:4px 0 6px;background:none;border:0;border-bottom:1px solid var(--line2);font:600 26px/1.2 var(--f-zhs);letter-spacing:.06em;color:var(--fg);outline:none}
  .qd-nm:focus{border-color:var(--acc)}
  .qd-meta{display:grid;grid-template-columns:repeat(4,minmax(0,1fr));gap:6px;margin:12px 0}
  .qd-meta button{display:grid;gap:6px;align-content:start;min-width:0;padding:8px 9px;text-align:left;background:var(--paper);box-shadow:0 0 0 1px var(--line2);
    font:600 12px/1.3 var(--f-zh);color:var(--fg);overflow:hidden;text-overflow:ellipsis}
  .qd-meta button:hover:not(:disabled){box-shadow:0 0 0 1px var(--acc)}
  .qd-meta button:disabled{color:var(--fg3)}
  .qd-meta small{font:600 7.5px/1 var(--f-mono);letter-spacing:.16em;color:var(--fg3);white-space:nowrap;overflow:hidden;text-overflow:ellipsis}
  .qd-tabs{display:flex;margin:0 -18px 0 -24px;border-top:1px solid var(--line)}
  .qd-tabs button{position:relative;flex:1;height:40px;display:flex;align-items:center;justify-content:center;gap:7px;font:600 12.5px/1 var(--f-zh);color:var(--fg3)}
  .qd-tabs button+button{border-left:1px solid var(--line)}
  .qd-tabs button s{text-decoration:none;font:600 7.5px/1 var(--f-mono);letter-spacing:.18em;opacity:.75}
  .qd-tabs button:hover,.qd-tabs button[aria-selected="true"]{color:var(--fg)}
  .qd-tabs button[aria-selected="true"]::after{content:"";position:absolute;left:16px;right:16px;bottom:-1px;height:2px;background:var(--acc)}
  .qd-body{position:relative;z-index:1;overflow-y:auto;padding:2px 18px 26px 24px}
  .qd-wm{position:absolute;right:-8px;bottom:58px;font:italic 400 120px/.8 var(--f-serif);color:var(--fg);opacity:.04;pointer-events:none}
  .qd-ft{position:relative;z-index:1;display:flex;align-items:center;gap:10px;padding:10px 18px 12px 24px;border-top:1px solid var(--line2);background:var(--plate)}
  .qd-ok{height:34px;padding:0 22px;background:var(--tag);color:var(--tag-ink);font:700 13px/1 var(--f-zh);letter-spacing:.12em}
  .qd-ok:hover{filter:brightness(1.15)}
  .qd-hint{min-width:0;font:11px/1.4 var(--f-zh);color:var(--fg3);overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
  .qd-ref{display:grid;grid-template-columns:auto minmax(0,1fr) auto;gap:10px;align-items:center;width:100%;margin-top:8px;padding:9px 10px;text-align:left;background:var(--paper);box-shadow:0 0 0 1px var(--line2)}
  .qd-ref:first-child{margin-top:16px}
  .qd-ref:hover{box-shadow:0 0 0 1px var(--acc)}
  .qd-ref code{font:700 11px/1 var(--f-mono);color:var(--acc-hi)}
  .qd-ref span{min-width:0;font:12.5px/1.4 var(--f-zh);color:var(--fg2);overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
  .qd-ref em{font:700 9px/1 var(--f-zh);font-style:normal;padding:4px 7px;background:var(--tag);color:var(--tag-ink)}
  .qd-note{margin:16px 0 0;font:12px/1.55 var(--f-zh);color:var(--fg3)}
  @media (max-width:860px){.qd-meta{grid-template-columns:repeat(2,minmax(0,1fr))}}
</style>
