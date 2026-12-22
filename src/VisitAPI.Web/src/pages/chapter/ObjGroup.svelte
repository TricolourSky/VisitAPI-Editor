<script>
  import { Q, touch, dig, put, del, qname, qafter, whenMenu, addMenu } from '../../shared/quest/index.js';
  import { M, toggle } from '../quest/menu.svelte.js';
  import Menu from '../quest/Menu.svelte';
  import ProofRow from './ProofRow.svelte';
  import { cui, goQuest, whenChip } from './chap.svelte.js';
  import { pad2 } from '../../lib/pages.js';
  import { t } from './copy.js';

  let { ch, s, n, rows, first, st } = $props();
  const wAt = $derived('c:when:' + s._id), oAt = $derived('c:addobj:' + s._id);
  const V = $derived.by(() => { Q.rev; Q.lang;
    const fin = dig(s, 'visitapi.autoFinish') === true;
    return {name:qname(s), ...whenChip(s, ch), fin, dlgOnly:dig(s, 'visitapi.dialogOnly') === true, no50:fin || !!qafter(s)}; });
  const flip = p => { if (dig(s, p) === true) del(s, p); else put(s, p, true); touch(); };
</script>

<div class="cz-grp" data-tour={first ? 'c_obj' : undefined}>
  <div class="cz-gh">
    <b>{pad2(n + 1)}</b>
    <button class="nm" type="button" data-cgoq={s._id} title={t('q_a_goto')} onclick={() => goQuest(s._id)}>{V.name}</button>
    <span class="chips" data-tour={first ? 'c_auto' : undefined}>
      <button type="button" data-cwhen={s._id} aria-pressed={V.on} aria-expanded={M.at === wAt} title={t('q_a_when')} onclick={() => toggle(wAt, () => whenMenu(cui(wAt), s, ch))}>{V.when} ▾</button>
      <button type="button" data-csw="{s._id}|visitapi.autoFinish" aria-pressed={V.fin} onclick={() => flip('visitapi.autoFinish')}>{t('q_ch_autoFinish')}</button>
      <button type="button" data-csw="{s._id}|visitapi.dialogOnly" aria-pressed={V.dlgOnly} onclick={() => flip('visitapi.dialogOnly')}>{t('q_ch_dlg')}</button>
      {#if V.no50}<span class="no50" title={t('q_no50', t('q_no50_both'))}>{t('q_no50s')}</span>{/if}
    </span>
    <button class="add" type="button" data-cobj={s._id} aria-expanded={M.at === oAt} onclick={() => toggle(oAt, () => addMenu(cui(oAt), s, 'obj'))}>{t('q_add_obj')}</button>
  </div>
  <Menu at={wAt} /><Menu at={oAt} />
  {#each rows as x (x.i)}<ProofRow {s} c={x.c} i={x.i} {st} />{:else}<p class="hint">{t('q_e_obj')}</p>{/each}
</div>

<style>
  .cz-grp{margin-bottom:14px}
  .cz-gh{display:flex;flex-wrap:wrap;align-items:center;gap:8px 10px;margin-bottom:4px;font:600 12px/1.4 var(--f-zh);color:var(--fg2)}
  .cz-gh b{font:400 16px/1 var(--f-serif);color:var(--fg3)}
  .nm{min-width:0;max-width:320px;overflow:hidden;text-overflow:ellipsis;white-space:nowrap;font:600 13px/1.4 var(--f-zh);color:var(--fg);text-align:left}
  .nm:hover{color:var(--acc-hi)}
  .chips{display:flex;flex-wrap:wrap;gap:4px}
  .chips button{height:22px;padding:0 7px;background:var(--ink2);font:600 10.5px/1 var(--f-zh);color:var(--fg2)}
  .chips button[aria-pressed="true"]{background:var(--tag);color:var(--tag-ink)}
  .chips button:hover{box-shadow:inset 0 0 0 1px var(--acc)}
  .chips .no50{align-self:center;padding:0 2px;font:600 10.5px/22px var(--f-zh);color:var(--warn);cursor:help}
  .add{margin-left:auto;height:22px;padding:0 8px;box-shadow:inset 0 0 0 1px var(--line3);font:600 11px/1 var(--f-zh);color:var(--fg)}
  .add:hover,.add[aria-expanded="true"]{color:var(--acc-hi);box-shadow:inset 0 0 0 1px var(--acc)}
  .hint{margin:0;padding:6px 0 6px 26px;font:12px/1.5 var(--f-zh);color:var(--fg3)}
</style>
