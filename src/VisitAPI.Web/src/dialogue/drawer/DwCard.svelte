<script>
  import { Q, touch, qtext, qafter, qafterName, qname, dig, put, del, setWhen, rewText, rowMenu, addMenu, qt } from '../../shared/quest/index.js';
  import { M, ui, toggle } from '../../pages/quest/menu.svelte.js';
  import Menu from '../../pages/quest/Menu.svelte';
  import ObjRow from '../../pages/quest/ObjRow.svelte';
  import { prevOf, whenOf, dropTimed, setText } from './qdraw.svelte.js';
  import { t } from '../copy.js';

  let { q, c } = $props();
  const V = $derived.by(() => {
    Q.rev; Q.lang;
    const w = whenOf(q, c), prev = c ? prevOf(q, c) : '';
    const line = w === 'timed' ? t('qd_w_timed') : w === 'after' ? (qafter(q) === prev ? t('qd_w_after_d', qname(Q.db.quests[prev])) : t('qd_w_after_x', qafterName(q)))
      : t(w === 'auto' ? 'qd_w_auto_d' : 'qd_w_manual_d');
    return {w, prev, line:line + (w !== 'timed' && c && !prev ? ' ' + t('qd_w_first') : ''), desc:qtext(q, 'description'),
      objs:q.conditions?.AvailableForFinish || [], rews:(q.rewards?.Success || []).map(rewText),
      fin:dig(q, 'visitapi.autoFinish') === true, only:dig(q, 'visitapi.dialogOnly') === true};
  });
  const when = v => { dropTimed(q, c); setWhen(q, v, v === 'after' ? V.prev : ''); touch(); };
  const flag = (k, on) => { if (on) put(q, k, true); else del(q, k); touch(); };
  const rew = i => { const at = 'rew:Success:' + i; toggle(at, () => rowMenu(ui(at), q, 'rew', i, 'Success')); };
</script>

{#snippet sec(n, key, code, what)}
  <div class="qd-sec"><b>{n}</b><h5>{t(key)}</h5><s>{code}</s><i></i>
    {#if what}<button class="qd-add" type="button" aria-expanded={M.at === 'dw-' + what} onclick={() => toggle('dw-' + what, () => addMenu(ui('dw-' + what), q, what))}>{t('qd_add_' + what)}</button>{/if}</div>
{/snippet}

{@render sec('01', 'qd_s_desc', 'DESCRIPTION')}
<textarea class="qd-ta" rows="3" spellcheck="false" placeholder={t('qd_desc_ph')} value={V.desc} oninput={e => setText(q, 'description', e.currentTarget.value)}></textarea>
{@render sec('02', 'qd_s_acc', 'ACCEPT')}
<div class="qd-sw">{#each ['manual', 'after', 'auto'] as w}<button type="button" aria-pressed={V.w === w} disabled={w === 'after' && !V.prev} onclick={() => when(w)}>{t('qd_w_' + w)}</button>{/each}</div>
<p class="qd-line">▸ {V.line}</p>
<p class="qd-no50">{qt('q_no50', qt('q_no50_after'))}</p>
{@render sec('03', 'qd_s_obj', 'OBJECTIVES · ' + V.objs.length, 'obj')}
<Menu at="dw-obj" />
{#each V.objs as x, i (x.id ?? i)}<ObjRow {q} c={x} {i} />{:else}<p class="qd-note">{t('qd_e_obj')}</p>{/each}
{@render sec('04', 'qd_s_fin', 'HANDOVER')}
<div class="qd-sw"><button type="button" aria-pressed={!V.fin} onclick={() => flag('visitapi.autoFinish', false)}>{t('qd_f_back')}</button>
  <button type="button" aria-pressed={V.fin} onclick={() => flag('visitapi.autoFinish', true)}>{t('qd_f_auto')}</button></div>
<div class="qd-sw"><button type="button" aria-pressed={V.only} onclick={() => flag('visitapi.dialogOnly', !V.only)}>{t('qd_dlg')}</button></div>
<p class="qd-line">▸ {t('qd_dlg_d')}</p>
<p class="qd-no50">{qt('q_no50', qt('q_no50_fin'))}</p>
{@render sec('05', 'qd_s_rew', 'REWARDS · ' + V.rews.length, 'rew')}
<Menu at="dw-rew" />
{#if V.rews.length}
  <div class="qd-rews">{#each V.rews as x, i}
    <div class="qd-rew"><small>{x.tag} · {x.label}</small><b>{x.v}</b>
      <button type="button" aria-label={qt('q_m_row')} aria-expanded={M.at === 'rew:Success:' + i} onclick={() => rew(i)}>⋮</button></div>{/each}</div>
  {#each V.rews as _, i}<Menu at={'rew:Success:' + i} />{/each}
{:else}<p class="qd-note">{t('qd_e_rew')}</p>{/if}

<style>
  .qd-sec{display:flex;align-items:baseline;gap:9px;margin:22px 0 10px}
  .qd-sec b{font:400 22px/1 var(--f-serif);color:var(--acc-hi)}
  .qd-sec h5{margin:0;font:700 13px/1 var(--f-zh);color:var(--fg)}
  .qd-sec s{text-decoration:none;font:600 7.5px/1 var(--f-mono);letter-spacing:.2em;color:var(--fg3);white-space:nowrap}
  .qd-sec i{flex:1;align-self:center;height:1px;background:var(--line2)}
  .qd-add{align-self:center;height:26px;padding:0 9px;border:1px dashed var(--line3);font:600 11.5px/1 var(--f-zh);color:var(--fg2)}
  .qd-add:hover,.qd-add[aria-expanded="true"]{border-color:var(--acc);color:var(--acc-hi)}
  .qd-ta{display:block;width:100%;min-height:64px;padding:8px 10px;resize:vertical;background:var(--paper);border:0;box-shadow:0 0 0 1px var(--line2);
    font:13px/1.65 var(--f-zh);color:var(--fg);outline:none}
  .qd-ta:focus{box-shadow:0 0 0 1px var(--acc)}
  .qd-sw{display:flex;flex-wrap:wrap;gap:6px}
  .qd-sw+.qd-sw{margin-top:6px}
  .qd-sw button{height:30px;padding:0 12px;box-shadow:0 0 0 1px var(--line2);font:600 12px/1 var(--f-zh);color:var(--fg2)}
  .qd-sw button:hover:not(:disabled){color:var(--fg);box-shadow:0 0 0 1px var(--line3)}
  .qd-sw button[aria-pressed="true"]{background:var(--acc-fill);color:var(--acc-ink);box-shadow:none}
  .qd-sw button:disabled{opacity:.4;cursor:not-allowed}
  .qd-line{margin:8px 0 0;font:11.5px/1.55 var(--f-zh);color:var(--fg2)}
  /* 「上一步完成后自动接」（startAfter）、「达成即自动交」（autoFinish）5.0 游戏不认：照样写，这里标一句 */
  .qd-no50{margin:4px 0 0;font:11px/1.5 var(--f-zh);color:var(--warn)}
  .qd-note{margin:4px 0 0;font:12px/1.55 var(--f-zh);color:var(--fg3)}
  .qd-rews{display:grid;grid-template-columns:repeat(auto-fill,minmax(150px,1fr));gap:6px}
  .qd-rew{display:grid;grid-template-columns:minmax(0,1fr) 26px;gap:6px 7px;align-items:center;padding:9px 6px 9px 10px;background:var(--paper);box-shadow:0 0 0 1px var(--line2)}
  .qd-rew small{grid-column:1/-1;font:600 7.5px/1.3 var(--f-mono);letter-spacing:.14em;color:var(--fg3);overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
  .qd-rew b{min-width:0;font:600 14px/1.2 var(--f-mono);color:var(--fg);overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
  .qd-rew button{width:26px;height:26px;font:700 14px/1 var(--f-ui);color:var(--fg2)}
  .qd-rew button:hover,.qd-rew button[aria-expanded="true"]{color:var(--acc-hi);background:var(--ink2)}
</style>
