<script>
  import { dlg, select } from '../../lib/dialogue.svelte.js';
  import { ISSUE_CATS } from '../../lib/dlgedit.js';
  import { t, issueMsg } from '../copy.js';

  const groups = $derived(ISSUE_CATS.map(c => [c, dlg.iss.filter(x => x.cat === c)]).filter(g => g[1].length));
  function go(g){
    if (!g) return;
    if (g.head){ dlg.sheet = {kind:'head', i:-1}; return; }
    if (g.trig != null){ const tr = dlg.doc.triggers[g.trig]; select((tr && tr.node !== '@start' && tr.node) || dlg.doc.start); dlg.sheet = {kind:'trig', i:g.trig}; return; }
    select(g.node, g.beat ?? 0);
    dlg.sheet = g.opt != null ? {kind:'opt', i:g.opt} : g.auto ? {kind:'auto', i:-1} : g.motion ? {kind:'motion', i:-1} : null;
  }
</script>

{#if !groups.length}<p class="say">✔ {t('iss_none')}</p>{/if}
{#each groups as [c, list]}
  <h4 class="sh-h4 ic-h {c}"><i></i>{t('ic_' + c)}<b>{list.length}</b></h4>
  <p class="sh-note ic-d">{t('ic_' + c + '_d')}</p>
  {#each list as x}
    <button class="iss-row" type="button" disabled={!x.go} onclick={() => go(x.go)}><code>{x.where}</code><span title={issueMsg(x.msg)}>{issueMsg(x.msg)}</span>{#if x.go}<svg viewBox="0 0 24 12" aria-hidden="true"><path d="M1 6h21M17 1l5 5-5 5"/></svg>{/if}</button>
  {/each}
{/each}

<style>
  .ic-h{display:flex;align-items:center;gap:8px}
  .ic-h i{width:8px;height:8px;transform:rotate(45deg);background:var(--bad)}
  .ic-h.dead i,.ic-h.orphan i,.ic-h.buildw i,.ic-h.loc i,.ic-h.shift i{background:var(--warn)}
  .ic-h b{margin-left:auto;padding:2px 6px;background:var(--tag);color:var(--tag-ink);font:700 10px/1 var(--f-mono)}
  .ic-d{margin:-2px 0 8px}
  .iss-row{display:grid;grid-template-columns:auto minmax(0,1fr) auto;gap:9px;align-items:center;width:100%;margin-bottom:5px;padding:8px 10px;text-align:left;background:var(--paper);box-shadow:0 0 0 1px var(--line2)}
  .iss-row:hover:not(:disabled){box-shadow:0 0 0 1px var(--acc)}
  .iss-row:disabled{opacity:1;cursor:default}
  .iss-row code{font:700 11px/1 var(--f-mono);color:var(--acc-hi);white-space:nowrap}
  .iss-row span{min-width:0;font:12px/1.4 var(--f-zh);color:var(--fg2);overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
  .iss-row svg{width:16px;height:9px;fill:none;stroke:var(--fg3);stroke-width:1.4}
</style>
