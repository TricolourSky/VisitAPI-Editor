<script>
  import { Q, touch, qname, qtext, createQuest, put, subConds, chapters } from '../../shared/quest/index.js';
  import { DW, steps, lastStep, place, setText } from './qdraw.svelte.js';
  import { pad2 } from '../../lib/pages.js';
  import { t } from '../copy.js';

  let { q, c } = $props();
  const nm = x => Q.db.quests[x] ? qname(Q.db.quests[x]) : String(x).slice(0, 8) + '…';
  const V = $derived.by(() => {
    Q.rev; Q.lang;
    const C = c ? Q.db.quests[c] : null, rows = C ? subConds(C) : [], s = rows.map(x => x.target), k = s.indexOf(q._id);
    return {C, rows, k, all:chapters().filter(x => x !== q._id).map(x => ({x, n:qname(Q.db.quests[x]), len:subConds(Q.db.quests[x]).length})),
      where:C ? (k > 0 ? t('qd_c_after', nm(s[k - 1])) : t('qd_c_head')) + (s[k + 1] ? t('qd_c_before', nm(s[k + 1])) : t('qd_c_last')) : ''};
  });
  const to = (x, after) => { place(q, x, after); touch(); };
  const pick = x => { if (x !== c) to(x, x ? lastStep(x, q._id) : ''); };
  const step = d => { const s = steps(c), k = s.indexOf(q._id); if (d < 0 ? k < 1 : k >= s.length - 1) return; to(c, d < 0 ? s[k - 2] || '' : s[k + 1]); };
  function fresh(){
    const id = createQuest(Q.db.owner[q._id], q.traderId, true), C = Q.db.quests[id];
    put(C, 'visitapi.chapter', true); C.QuestName = t('ch_new_name');
    for (const L of ['ch', 'en']) (Q.db.locales[L] ??= {})[C.name] = t('ch_new_name');
    to(id, '');
  }
</script>

<div class="qd-chips">
  {#each V.all as h (h.x)}<button type="button" aria-pressed={h.x === c} onclick={() => pick(h.x)}>{h.n}<s>{h.len}</s></button>{/each}
  <button type="button" aria-pressed={!c} onclick={() => pick(null)}>{t('qd_c_none')}</button>
  <button class="qd-newc" type="button" onclick={fresh}>{t('qd_c_new')}</button>
</div>
{#if !V.C}<p class="qd-note">{t('qd_c_out')}</p>
{:else}
  <label class="qd-fld"><small>CHAPTER · {t('qd_c_name')}</small>
    <input value={qtext(V.C, 'name')} spellcheck="false" oninput={e => setText(V.C, 'name', e.currentTarget.value)} /></label>
  <div class="qd-place"><b>{t('qd_c_at', V.k + 1, V.where)}</b><i>{t('qd_c_hint')}</i></div>
  <ol class="qd-steps">
    <li><button class="qd-first" type="button" onclick={() => to(c, '')}>{t('qd_c_first')}</button></li>
    {#each V.rows as x, i (x)}
      {#if x.target === q._id}
        <li class="me"><b>{pad2(i + 1)}</b><span>{nm(x.target)}</span>{#if x.isFinisher}<em>{t('qd_c_fin')}</em>{/if}<em class="qd-me">{t(DW.mode === 'new' ? 'qd_new' : 'qd_c_me')}</em>
          <button class="mv" type="button" title={t('qd_c_up')} aria-label={t('qd_c_up')} disabled={!i} onclick={() => step(-1)}>↑</button>
          <button class="mv" type="button" title={t('qd_c_down')} aria-label={t('qd_c_down')} disabled={i >= V.rows.length - 1} onclick={() => step(1)}>↓</button></li>
      {:else}
        <li><button type="button" onclick={() => to(c, x.target)}><b>{pad2(i + 1)}</b><span>{nm(x.target)}</span>{#if x.isFinisher}<em>{t('qd_c_fin')}</em>{/if}</button></li>
      {/if}
    {/each}
  </ol>
{/if}

<style>
  .qd-chips{display:flex;flex-wrap:wrap;gap:6px;margin-top:14px}
  .qd-chips button{display:inline-flex;align-items:center;gap:7px;height:28px;padding:0 10px;box-shadow:0 0 0 1px var(--line2);font:600 12px/1 var(--f-zh);color:var(--fg2)}
  .qd-chips button s{text-decoration:none;font:600 9px/1 var(--f-mono);opacity:.7}
  .qd-chips button:hover{color:var(--fg);box-shadow:0 0 0 1px var(--line3)}
  .qd-chips button[aria-pressed="true"]{background:var(--acc-fill);color:var(--acc-ink);box-shadow:none}
  .qd-chips .qd-newc{box-shadow:none;border:1px dashed var(--line3)}
  .qd-note{margin:14px 0 0;font:12px/1.55 var(--f-zh);color:var(--fg3)}
  .qd-fld{display:grid;gap:6px;margin-top:16px}
  .qd-fld small{font:600 7.5px/1 var(--f-mono);letter-spacing:.18em;color:var(--fg3)}
  .qd-fld input{height:34px;padding:0 10px;background:var(--paper);border:0;box-shadow:0 0 0 1px var(--line2);font:600 13px/1 var(--f-zh);color:var(--fg);outline:none}
  .qd-fld input:focus{box-shadow:0 0 0 1px var(--acc)}
  .qd-place{margin:14px 0 10px;padding:8px 10px;border-left:2px solid var(--acc);background:color-mix(in srgb,var(--acc) 7%,transparent)}
  .qd-place b{display:block;font:600 12.5px/1.45 var(--f-zh);color:var(--fg)}
  .qd-place i{display:block;margin-top:3px;font:11px/1.4 var(--f-zh);font-style:normal;color:var(--fg3)}
  .qd-steps{list-style:none;margin:0;padding:0;display:grid;gap:5px}
  .qd-steps button:not(.mv),.qd-steps li.me{display:flex;align-items:center;gap:10px;width:100%;min-height:36px;padding:7px 10px;text-align:left;background:var(--paper);
    box-shadow:0 0 0 1px var(--line2);font:12.5px/1.3 var(--f-zh);color:var(--fg2)}
  .qd-steps button:not(.mv):hover{color:var(--fg);box-shadow:0 0 0 1px var(--acc)}
  .qd-steps li.me{box-shadow:0 0 0 2px var(--acc);color:var(--fg)}
  .qd-steps b{font:400 17px/1 var(--f-serif);color:var(--fg3)}
  .qd-steps span{min-width:0;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
  .qd-steps em{flex:none;padding:3px 6px;background:var(--tag);color:var(--tag-ink);font:700 8.5px/1 var(--f-mono);font-style:normal;letter-spacing:.14em}
  .qd-steps .qd-me{margin-left:auto;background:var(--acc-fill);color:var(--acc-ink)}
  .qd-steps .qd-first{justify-content:center;border:1px dashed var(--line3);box-shadow:none;color:var(--fg3)}
  .mv{flex:none;width:26px;height:26px;box-shadow:inset 0 0 0 1px var(--line2);font:600 13px/1 var(--f-ui);color:var(--fg2)}
  .mv:hover:not(:disabled){color:var(--acc-hi);box-shadow:inset 0 0 0 1px var(--acc)}
  .mv:disabled{opacity:.35}
</style>
