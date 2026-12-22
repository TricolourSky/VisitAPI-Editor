<script>
  import { Q, linksFor, trigsFor, qlangs, qlangLabel, curQuest, qname, setQuestName, dig } from '../../shared/quest/index.js';
  import { P } from './page.svelte.js';
  import { closeMenu } from './menu.svelte.js';
  import CardSheet from './CardSheet.svelte';
  import DlgSheet from './DlgSheet.svelte';
  import FailSheet from './FailSheet.svelte';
  import PropSheet from './PropSheet.svelte';
  import Envelope from './Envelope.svelte';
  import Editable from './Editable.svelte';
  import { drag } from '../chapter/pan.svelte.js';
  import { t } from './copy.js';

  const TABS = [['card', 'q_pane_card', 'q_tip_card'], ['dlg', 'q_pane_link', 'q_tip_link'], ['fail', 'q_pane_fail', 'q_tip_fail'], ['prop', 'q_pane_prop', 'q_tip_prop']];
  const dot = $derived.by(() => { Q.rev; const q = curQuest();
    return {card:(q.conditions?.AvailableForFinish || []).length, dlg:linksFor(Q.cur).length + trigsFor(Q.cur).length, fail:(q.conditions?.Fail || []).length + (q.rewards?.Fail || []).length}; });
  const sheet = k => { P.sheet = k; closeMenu(); };
  const V = $derived.by(() => {
    Q.rev; Q.lang;
    const q = curQuest(), L = Q.db.locales[Q.lang] || {};
    return {q, name:q.name && Object.hasOwn(L, q.name) ? L[q.name] : qname(q), stamp:dig(q, 'visitapi.dialogOnly') === true, file:Q.db.owner[Q.cur] || '—'};
  });
  const setName = v => setQuestName(V.q, v);
  let col = $state(), tool = $state();
  $effect(() => { Q.cur; if (tool) tool.scrollTop = 0; });
  function hdrag(e){
    if (e.button !== 0) return;
    e.preventDefault();
    const h0 = P.mailH ?? 232, y0 = e.clientY, H = col.clientHeight;
    drag(ev => { P.mailH = Math.max(74, Math.min(H - 150, h0 - ev.clientY + y0)); });
  }
</script>

<div class="wo-edit" bind:this={col}>
  <div class="qstates" role="tablist" data-tour="q_pane">
    {#each TABS as [k, n, tip]}
      <button class="wo-sht" type="button" role="tab" data-pane={k} aria-selected={P.sheet === k} title={t(tip)} onclick={() => sheet(k)}>{t(n)}{#if dot[k]}<i></i>{/if}</button>
    {/each}
    <span class="sp"></span>
    <div class="seg" role="group" aria-label={t('q_contentlang')} title={t('q_contentlang')}>
      {#each qlangs() as l}<button type="button" data-l={l} aria-pressed={Q.lang === l} onclick={() => { Q.lang = l; }}>{qlangLabel(l)}</button>{/each}
    </div>
  </div>
  <div class="tool wo-body" bind:this={tool}>
    <div class="thead">
      <span class="slab"></span>
      <Editable tag="h3" cls="wo-title" value={V.name} set={setName} one ph={t('q_name_ph')} data-f="__name" />
      <em>{t(TABS.find(x => x[0] === P.sheet)[1])}</em>
      {#if V.stamp}<span class="tag acc">{t('woStamp')}</span>{/if}
      <span class="sp"></span>
      <span class="spec" title={V.file}><span class="id">{V.file}</span><span>· № {Q.cur.slice(-4).toUpperCase()}</span></span>
    </div>
    {#if P.sheet === 'card'}<CardSheet />
    {:else if P.sheet === 'dlg'}<DlgSheet />
    {:else if P.sheet === 'fail'}<FailSheet />
    {:else}<PropSheet />{/if}
    <div class="tpad"></div>
  </div>
  <!-- svelte-ignore a11y_no_static_element_interactions -->
  <div class="hsplit" title={t('woDragH')} onpointerdown={hdrag}></div>
  <Envelope h={P.mailH} />
</div>

<style>
  .wo-edit{flex:1;display:flex;flex-direction:column;min-width:0;min-height:0;padding:16px 20px 16px 24px}
  .qstates{flex:none;display:flex;align-items:stretch;height:30px;background:var(--plate);box-shadow:inset 0 0 0 1px var(--line2)}
  .wo-sht{position:relative;padding:0 14px;font:600 11.5px/1 var(--f-zh);letter-spacing:.08em;color:var(--fg2);white-space:nowrap;transition:background .15s,color .15s}
  .wo-sht+.wo-sht::before{content:"";position:absolute;left:0;top:8px;bottom:8px;width:1px;background:var(--line2)}
  .wo-sht:hover{color:var(--fg);background:var(--ink2)}
  .wo-sht[aria-selected="true"]{background:var(--tag);color:var(--tag-ink)}
  .wo-sht[aria-selected="true"]::before,.wo-sht[aria-selected="true"]+.wo-sht::before{display:none}
  .wo-sht i{display:inline-block;width:5px;height:5px;margin-left:6px;background:var(--acc);vertical-align:middle}
  .wo-sht[aria-selected="true"] i{background:var(--tag-ink)}
  .sp{flex:1}
  .seg{align-self:center;display:flex;margin-right:4px;box-shadow:inset 0 0 0 1px var(--line3)}
  .seg button{height:22px;padding:0 9px;font:600 10px/1 var(--f-mono);letter-spacing:.1em;color:var(--fg2);transition:background .2s,color .2s}
  .seg button[aria-pressed="true"]{background:var(--tag);color:var(--tag-ink)}
  .seg button:not([aria-pressed="true"]):hover{color:var(--acc-hi)}
  .tool{--p2:color-mix(in srgb,var(--ink2) 55%,var(--plate));flex:1;min-height:0;overflow:auto;margin-top:4px;background:var(--plate);box-shadow:0 0 0 1px var(--line2),0 14px 34px var(--sh);outline:1px dashed var(--line3);outline-offset:-6px}
  .thead{display:flex;align-items:center;gap:10px;padding:11px 14px;background:var(--p2);border-bottom:1px solid var(--line)}
  .thead .slab{flex:none;width:6px;align-self:stretch;min-height:30px;background:var(--acc)}
  .thead :global(.wo-title){margin:0;min-width:0;max-width:60%;font:700 17px/1.3 var(--f-zh);letter-spacing:.03em;color:var(--fg)}
  .thead em{flex:none;font:12px/1 var(--f-zh);font-style:normal;color:var(--fg3)}
  .thead .tag{flex:none;letter-spacing:.2em}
  .thead .spec{flex:none;display:flex;gap:4px;max-width:38%;padding:3px 8px;background:var(--plate);box-shadow:inset 0 0 0 1px var(--line2);font:500 9px/1.5 var(--f-mono);letter-spacing:.1em;color:var(--fg2);white-space:nowrap}
  .thead .spec .id{min-width:0;overflow:hidden;text-overflow:ellipsis}
  .tpad{height:14px}
  .hsplit{flex:none;display:grid;place-items:center;height:12px;cursor:ns-resize;touch-action:none}
  .hsplit::after{content:"";height:3px;width:46px;background:repeating-linear-gradient(90deg,var(--line3) 0 3px,transparent 3px 6px)}
  .hsplit:hover::after{background:repeating-linear-gradient(90deg,var(--acc) 0 3px,transparent 3px 6px)}
  .tool :global(.wo-row){position:relative;display:flex;flex-wrap:wrap;align-items:center;gap:6px 10px;margin:0 0 2px;padding:8px 11px 8px 14px;background:var(--p2);box-shadow:inset 0 0 0 1px var(--line)}
  .tool :global(.wo-row::before){content:"";position:absolute;left:0;top:0;bottom:0;width:3px;background:var(--line2)}
  .tool :global(.wo-row.gate::before){background:var(--peri)}
  .tool :global(.wo-row.goal::before){background:var(--acc)}
  .tool :global(.wo-row.fail::before){background:var(--bad)}
  .tool :global(.wo-row:hover){background:var(--ink2)}
  .tool :global(.wo-row .ty){flex:none;padding:3px 6px;box-shadow:inset 0 0 0 1px var(--fg2);font:700 8.5px/1 var(--f-mono);letter-spacing:.14em;color:var(--fg)}
  .tool :global(.wo-row .tt){flex:1 1 auto;min-width:0;font:12.5px/1.5 var(--f-zh);color:var(--fg)}
  .tool :global(.wo-row .tt b){margin-left:6px;font:600 12px/1 var(--f-mono)}
  .tool :global(.wo-row .pg){font:500 11px/1 var(--f-mono);color:var(--fg3)}
  .tool :global(.wo-row .dots){flex:none;width:24px;height:24px;font:700 14px/1 var(--f-ui);color:var(--fg2)}
  .tool :global(.wo-row .dots:hover),.tool :global(.wo-row .dots[aria-expanded="true"]){color:var(--acc-hi);background:var(--ink2)}
  .tool :global(.wo-none){margin:0 0 2px;padding:9px 11px;outline:1px dashed var(--line2);outline-offset:-1px;font:12px/1.5 var(--f-zh);color:var(--fg3)}
  .tool :global(.wo-none.bad){color:var(--bad);outline-color:var(--bad)}
  .tool :global(.tcards){display:flex;flex-wrap:wrap;gap:2px;margin:0 0 2px}
  .tool :global(.tcards .wm){flex-basis:100%}
  .tool :global(.tcard){position:relative;display:flex;align-items:center;gap:10px;min-width:184px;padding:7px 30px 7px 11px;background:var(--p2);box-shadow:inset 0 0 0 1px var(--line)}
  .tool :global(.tcard:hover){background:var(--ink2)}
  .tool :global(.tcard .ic){flex:none;width:36px;height:36px;display:grid;place-items:center;background:var(--plate);box-shadow:inset 0 0 0 1px var(--line2);font:600 9px/1 var(--f-mono);color:var(--fg2)}
  .tool :global(.tcard .rl){display:block;font:600 9px/1 var(--f-mono);letter-spacing:.1em;color:var(--fg3);text-transform:uppercase}
  .tool :global(.tcard .rv){display:block;margin-top:4px;font:600 12.5px/1 var(--f-zh);color:var(--fg)}
  .tool :global(.tcard .dots){position:absolute;right:2px;top:50%;width:24px;height:24px;transform:translateY(-50%);font:700 14px/1 var(--f-ui);color:var(--fg3)}
  .tool :global(.tcard .dots:hover),.tool :global(.tcard .dots[aria-expanded="true"]){color:var(--acc-hi);background:var(--ink2)}
  .tool :global(.tcard.pre){background:transparent;box-shadow:none;outline:1px dashed var(--line2);outline-offset:-1px}
  .tool :global(.tcard.pre .ic){background:var(--p2)}
  @media (max-width:1180px){.tool{max-height:70vh}}
  @media (max-width:860px){.wo-edit{padding:12px}.qstates{overflow-x:auto}.wo-sht{padding:0 10px}.thead :global(.wo-title){max-width:none}}
</style>
