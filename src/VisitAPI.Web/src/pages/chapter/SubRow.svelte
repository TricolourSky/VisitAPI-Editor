<script>
  import { Q, dig, qname, qafter, failOk, issueText, subMenu } from '../../shared/quest/index.js';
  import { M, toggle } from '../quest/menu.svelte.js';
  import Menu from '../quest/Menu.svelte';
  import { cui, goQuest, whenChip } from './chap.svelte.js';
  import { pad2 } from '../../lib/pages.js';
  import { t } from './copy.js';

  let { ch, c, i, st } = $props();
  const at = $derived('c:sub:' + i);
  const V = $derived.by(() => {
    Q.rev; Q.lang;
    const s = Q.db.quests[c.target], id = c.target, end = c.isFinisher === true, failok = failOk(c);
    if (!s) return {s:null, id, end, failok, miss:t('q_sub_missing', String(id || '').slice(0, 8))};
    const iss = (Q.db.issues || []).filter(e => e.questId === id);
    return {s, id, end, failok, name:qname(s), ...whenChip(s, ch),
      fin:dig(s, 'visitapi.autoFinish') === true, dlgOnly:dig(s, 'visitapi.dialogOnly') === true, hidden:s.notDisplayedQuest === true,
      no50:dig(s, 'visitapi.autoFinish') === true || !!qafter(s),
      stat:t('q_sub_stat', (s.conditions?.AvailableForFinish || []).length, Object.keys(s.notes || {}).length),
      iss:iss.length ? {bad:iss.some(e => e.level === 'err'), text:issueText(iss.find(e => e.level === 'err') || iss[0]), more:iss.length > 1 ? t('czIssueN', iss.length) : ''} : null};
  });
</script>

<div class="cz-sub {st}" class:fin={V.end} class:warn={V.iss && !V.iss.bad} class:bad={!V.s || V.iss?.bad} class:now={st === 'now'} data-csub={V.id}>
  <span class="no">{pad2(i + 1)}</span>
  <span class="tx">
    {#if V.s}<button class="nm" type="button" data-gotoq={V.id} title={t('q_a_goto')} onclick={() => goQuest(V.id)}>{V.name}</button>
    {:else}<span class="nm miss">{V.miss}</span>{/if}
    {#if V.s}<small class="cz-ct">{V.stat}</small>{/if}
    {#if V.iss}<span class="cz-wn" class:bad={V.iss.bad}>{V.iss.text}{V.iss.more ? ' · ' + V.iss.more : ''}</span>{/if}
  </span>
  {#if V.s}
    <span class="cz-chips">
      <span class:on={V.on}>{V.when}</span>
      {#if V.fin}<span>{t('q_ch_autoFinish')}</span>{/if}
      {#if V.dlgOnly}<span>{t('q_ch_dlg')}</span>{/if}
      {#if V.no50}<span class="no50" title={t('q_no50', t('q_no50_both'))}>{t('q_no50s')}</span>{/if}
      {#if V.hidden}<span class="hd" title={t('ch_hidden_sub_d')}>{t('ch_hidden_sub')}</span>{/if}
      {#if V.failok}<span class="ok" title={t('ch_failok_on')}>{t('ch_failok')}</span>{/if}
      {#if V.end}<span class="end">{t('q_ch_fin')}</span>{/if}
    </span>
  {/if}
  <button class="dt" type="button" data-menu="sub" data-i={i} aria-label={t('q_m_row')} aria-expanded={M.at === at} onclick={() => toggle(at, () => subMenu(cui(at), ch, i))}>⋮</button>
</div>
<Menu {at} />

<style>
  .cz-sub{position:relative;display:flex;align-items:center;gap:10px;margin:0 0 2px;padding:8px 11px 8px 14px;background:var(--p2);box-shadow:inset 0 0 0 1px var(--line)}
  .cz-sub::before{content:"";position:absolute;left:0;top:0;bottom:0;width:3px;background:var(--peri)}
  .cz-sub:hover{background:var(--ink2)}
  .cz-sub.fin::before{background:var(--fg)}
  .cz-sub.now::before{background:var(--acc)}
  .cz-sub.now{box-shadow:inset 0 0 0 1px var(--acc)}
  .cz-sub.done .nm{color:var(--fg3);text-decoration:line-through}
  .cz-sub.wait{opacity:.6}
  .cz-sub.wait:hover,.cz-sub.wait:focus-within{opacity:1}
  .cz-sub.warn::before{background:var(--warn)}
  .cz-sub.bad::before{background:var(--bad)}
  .no{flex:none;padding:3px 6px;box-shadow:inset 0 0 0 1px var(--fg2);font:700 8.5px/1 var(--f-mono);letter-spacing:.14em;color:var(--fg)}
  .tx{flex:1;min-width:0;display:grid;gap:2px}
  .nm{min-width:0;text-align:left;font:600 12.5px/1.4 var(--f-zh);color:var(--fg);overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
  button.nm:hover{color:var(--acc-hi)}
  .nm.miss{color:var(--bad)}
  .cz-ct{font:500 10px/1.4 var(--f-mono);color:var(--fg3)}
  .cz-wn{font:11.5px/1.45 var(--f-zh);color:var(--warn)}
  .cz-wn.bad{color:var(--bad)}
  .cz-chips{display:flex;flex-wrap:wrap;justify-content:flex-end;gap:4px;max-width:46%}
  .cz-chips span{max-width:100%;padding:3px 6px;box-shadow:inset 0 0 0 1px var(--line3);font:600 10.5px/1.2 var(--f-zh);color:var(--fg2);overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
  .cz-chips span.on{color:var(--fg);box-shadow:inset 0 0 0 1px var(--fg2)}
  .cz-chips span.end{background:var(--tag);box-shadow:none;color:var(--tag-ink)}
  .cz-chips span.ok{box-shadow:inset 0 0 0 1px var(--ok);color:var(--ok)}
  .cz-chips span.hd,.cz-chips span.ok,.cz-chips span.no50{cursor:help}
  .cz-chips span.no50{box-shadow:inset 0 0 0 1px var(--warn);color:var(--warn)}
  .dt{flex:none;width:24px;height:24px;color:var(--fg2);font:700 14px/1 var(--f-ui)}
  .dt:hover,.dt[aria-expanded="true"]{color:var(--acc-hi);background:var(--ink2)}
</style>
