<script>
  import { Q, curQuest, objText, rewText } from '../../shared/quest/index.js';
  import { M, rowAt, addAt } from './menu.svelte.js';
  import Sec from './Sec.svelte';
  import Menu from './Menu.svelte';
  import { kindCode, rewCode } from './kinds.js';
  import { t } from './copy.js';

  const V = $derived.by(() => { Q.rev; Q.lang; const q = curQuest();
    return {q, conds:(q.conditions?.Fail || []).map(objText), pens:(q.rewards?.Fail || []).map(r => ({...rewText(r), code:rewCode(r)}))}; });
</script>

<p class="note">{@html t('q_fail_note')}</p>
<Sec title={t('q_sec_failc')} code="FAIL" count={V.conds.length} at="failc" addT={t('q_add')} add={() => addAt(V.q, 'failc', 'failc')}>
  {#each V.conds as c, i}
    <div class="wo-row fail"><span class="pg">✕</span><span class="ty" title={c.kind}>{kindCode(c.kind)}</span><span class="tt">{c.text}</span>
      <button class="dots" type="button" data-menu="failc" data-i={i} aria-label={t('q_m_row')} aria-expanded={M.at === 'failc:' + i} onclick={() => rowAt(V.q, 'failc:' + i, 'failc', i)}>⋮</button></div>
    <Menu at={'failc:' + i} />
  {:else}<p class="wo-none">{t('q_e_failc')}</p>{/each}
</Sec>
<Sec title={t('q_sec_failr')} code="PENALTY" count={V.pens.length} at="failr" addT={t('q_add')} add={() => addAt(V.q, 'failr', 'failr')}>
  {#each V.pens as r, i}
    <div class="wo-row fail"><span class="pg">−</span><span class="ty">{r.code}</span><span class="tt">{r.label} <b>{r.v}</b></span>
      <button class="dots" type="button" data-menu="rew" data-grp="Fail" data-i={i} aria-label={t('q_m_row')} aria-expanded={M.at === 'rew:Fail:' + i} onclick={() => rowAt(V.q, 'rew:Fail:' + i, 'rew', i, 'Fail')}>⋮</button></div>
    <Menu at={'rew:Fail:' + i} />
  {:else}<p class="wo-none">{t('q_e_failr')}</p>{/each}
</Sec>

<style>
  .note{margin:12px 14px 0;padding:10px 12px;border-left:2px solid var(--bad);background:color-mix(in srgb,var(--bad) 6%,transparent);font:12.5px/1.75 var(--f-zh);color:var(--fg2)}
  .wo-row.fail .ty{box-shadow:inset 0 0 0 1px var(--bad);color:var(--bad)}
  .wo-row.fail .pg{color:var(--bad)}
</style>
