<script>
  import { Q, touch, dig, put, del, qtext, qsetText, subConds, chainSubs, addMenu, qt } from '../../shared/quest/index.js';
  import { toast } from '../../lib/shell.svelte.js';
  import { M, toggle, closeMenu } from '../quest/menu.svelte.js';
  import Menu from '../quest/Menu.svelte';
  import Hint from '../quest/Hint.svelte';
  import Editable from '../quest/Editable.svelte';
  import Banner from './Banner.svelte';
  import ObjGroup from './ObjGroup.svelte';
  import ProofRow from './ProofRow.svelte';
  import Journal from './Journal.svelte';
  import Items from './Items.svelte';
  import SubRow from './SubRow.svelte';
  import Step from './Step.svelte';
  import { C, cui } from './chap.svelte.js';
  import { t } from './copy.js';

  let { ch } = $props();
  const ST = ['locked', 'active', 'done'];
  const V = $derived.by(() => {
    Q.rev; Q.lang;
    /* 文件里同一条任务可能写了两次：下面按任务只列一份（任务 id 是键，重样会卡住整页），子任务清单照文件一行一条、能删 */
    const conds = subConds(ch), subs = [...new Set(conds.map(c => Q.db.quests[c.target]))].filter(s => s && s !== ch);
    const shown = subs.filter(s => s.notDisplayedQuest !== true), aff = s => s.conditions?.AvailableForFinish || [];
    const child = (s, c) => !!c.parentId && aff(s).some(x => x.id === c.parentId);
    const act = C.st === 0 ? -1 : C.st === 2 ? subs.length : 0;
    const state = i => C.st === 0 ? 'wait' : i < act ? 'done' : i === act ? 'now' : 'wait';
    return {conds, subs, act, desc:qtext(ch, 'description'), mail:dig(ch, 'visitapi.mailRewardsOnly') === true,
      groups:shown.map(s => ({s, n:subs.indexOf(s), st:state(subs.indexOf(s)), rows:aff(s).map((c, i) => ({c, i})).filter(x => !child(s, x.c))})),
      opt:shown.flatMap(s => aff(s).map((c, i) => ({s, c, i, st:state(subs.indexOf(s))})).filter(x => child(s, x.c))),
      sst:conds.map(c => { const i = subs.indexOf(Q.db.quests[c.target]); return i < 0 ? 'wait' : state(i); })};
  });
  const setDesc = v => { qsetText(ch, 'description', v); touch(); };
  const flipMail = () => { if (V.mail) del(ch, 'visitapi.mailRewardsOnly'); else put(ch, 'visitapi.mailRewardsOnly', true); touch(); };
  const addSub = () => toggle('c:sub', () => { C.step = null; addMenu(cui('c:sub'), ch, 'sub'); });
  const chain = () => { const n = chainSubs(ch); toast(qt('q_chain_done', n), n ? 'ok' : ''); };
  const step = () => { closeMenu(); C.step = C.step ? null : {k:''}; };
</script>

<div class="cz-proof {ST[C.st]}">
  <Banner {ch} />
  <div class="cz-body">
    <Editable cls="cz-desc" value={V.desc} set={setDesc} ph={t('czDescPh')} data-cf="description" />
    <button class="cz-mail" type="button" data-csw="{ch._id}|visitapi.mailRewardsOnly" aria-pressed={V.mail} title={t('ch_mailq_d')} onclick={flipMail}><i></i>{t('ch_mailq')}</button>

    <div class="csec"><span class="nm">{t('q_prev_main')}</span><s>MAIN</s><u class:n0={!V.groups.length}>{V.groups.length}</u></div>
    {#if V.groups.length}<p class="cz-no50">{qt('q_no50', qt('q_no50_both'))}</p>{/if}
    {#each V.groups as g, k (g.s._id)}<ObjGroup {ch} s={g.s} n={g.n} rows={g.rows} first={k === 0} st={g.st} />
    {:else}<p class="cz-none bad">{t('ch_no_subs')}</p>{/each}
    <button class="cz-stepb" type="button" data-cstep aria-expanded={!!C.step} onclick={step}>{t('st_btn')}</button>
    {#if C.step}<Step {ch} />{/if}

    <div class="csec"><span class="nm">{t('q_prev_opt')}</span><s>OPTIONAL</s><u class:n0={!V.opt.length}>{V.opt.length}</u></div>
    <div class="cz-opt">
      {#each V.opt as x (x.s._id + ':' + x.i)}<ProofRow s={x.s} c={x.c} i={x.i} st={x.st} />{:else}<p class="cz-none">{t('ch_opt_hint')}</p>{/each}
    </div>

    <div class="csec"><span class="nm">{t('q_prev_notes')}</span><s>JOURNAL</s></div>
    <Journal {ch} subs={V.subs} act={V.act} st={C.st} />

    <div class="csec"><span class="nm">{t('q_prev_items')}</span><s>ITEMS</s><button class="add" type="button" data-cadd="item" onclick={() => addMenu(cui('c:item'), ch, 'item')}>{t('q_add_item')}</button></div>
    <Items {ch} subs={V.subs} />

    <div class="csec"><span class="nm">{t('czSubs')}</span><s>SUB-QUESTS</s><u class:n0={!V.conds.length}>{V.conds.length}</u>
      <button class="add" type="button" data-tour="c_sub" data-cadd="sub" aria-expanded={M.at === 'c:sub'} onclick={addSub}>{t('q_add_sub')}</button></div>
    <Menu at="c:sub" />
    {#each V.conds as c, i (c)}<SubRow {ch} {c} {i} st={V.sst[i]} />{:else}<p class="cz-empty">{t('q_e_subs')}</p>{/each}
    {#if V.conds.length > 1}
      <div class="csec"><span class="nm">{t('q_chap_chain')}</span><s>CHAIN</s><span class="hint"><Hint k="q_chap_chain" /></span>
        <button class="add" type="button" data-chain title={t('q_chap_chain_d')} onclick={chain}>{t('q_chap_chain_btn')}</button></div>
      <p class="cz-no50">{qt('q_no50', qt('q_no50_after'))}</p>
    {/if}
    <div class="pad"></div>
  </div>
</div>

<style>
  .cz-proof{--p2:color-mix(in srgb,var(--ink2) 55%,var(--plate));padding:14px 14px 0}
  .locked .cz-body{filter:grayscale(1);opacity:.6}
  .cz-body :global(.cz-desc){margin:12px 0 0;font:13px/1.85 var(--f-zh);color:var(--fg2);min-height:1.8em}
  .cz-mail{display:inline-flex;align-items:center;gap:8px;margin-top:10px;height:26px;padding:0 10px;box-shadow:inset 0 0 0 1px var(--line3);font:600 11px/1 var(--f-zh);color:var(--fg2)}
  .cz-mail i{width:11px;height:11px;box-shadow:inset 0 0 0 1.5px var(--fg3)}
  .cz-mail[aria-pressed="true"]{color:var(--acc-hi);box-shadow:inset 0 0 0 1px var(--acc)}
  .cz-mail[aria-pressed="true"] i{background:var(--acc);box-shadow:none}
  .csec{display:flex;align-items:center;gap:8px;padding:16px 0 6px;font:700 9.5px/1 var(--f-mono);letter-spacing:.2em;color:var(--acc-hi);text-transform:uppercase}
  .csec .nm::before{content:"/ "}
  .csec s{text-decoration:none;font:500 8.5px/1 var(--f-mono);letter-spacing:.22em;color:var(--fg3)}
  .csec u{text-decoration:none;padding:1px 5px;box-shadow:inset 0 0 0 1px var(--line2);font:600 9px/1.5 var(--f-mono);color:var(--fg3)}
  .csec u.n0{opacity:.5}
  .csec .hint{flex:1;min-width:0;letter-spacing:0;text-transform:none}
  .csec .add{margin-left:auto;padding:4px 8px;font:600 10px/1 var(--f-mono);letter-spacing:.08em;color:var(--fg3);text-transform:none;transition:background .15s,color .15s}
  .csec .add:hover,.csec .add[aria-expanded="true"]{background:var(--tag);color:var(--tag-ink)}
  .cz-stepb{display:block;width:100%;height:34px;margin-top:6px;outline:1px dashed var(--acc);outline-offset:-1px;font:600 12px/1 var(--f-zh);color:var(--acc-hi);text-align:center;transition:background .15s}
  .cz-stepb:hover,.cz-stepb[aria-expanded="true"]{background:color-mix(in srgb,var(--acc) 8%,transparent)}
  .cz-proof .cz-body :global(.cz-step){margin:8px 0 0}
  .cz-none{margin:0;padding:9px 11px;outline:1px dashed var(--line2);outline-offset:-1px;font:12px/1.5 var(--f-zh);color:var(--fg3)}
  .cz-none.bad{color:var(--bad);outline-color:var(--bad)}
  .cz-empty{margin:0;padding:9px 11px;outline:1px dashed var(--bad);outline-offset:-1px;font:12px/1.5 var(--f-zh);color:var(--bad)}
  .cz-no50{margin:0 0 8px;font:11.5px/1.5 var(--f-zh);color:var(--warn)}
  .pad{height:14px}
</style>
