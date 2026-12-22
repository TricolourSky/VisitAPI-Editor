<script>
  import { Q, qname, issueText, subConds } from '../../shared/quest/index.js';
  import { chIssues, issueChap } from './chap.svelte.js';
  import { t } from './copy.js';

  let { ch } = $props();
  const E = $derived.by(() => { Q.rev; Q.lang;
    const mine = new Set(ch ? [ch._id, ...subConds(ch).map(c => c.target)] : []);
    return chIssues().map(e => ({e, mine:mine.has(e.questId), n:Q.db.quests[e.questId] ? qname(Q.db.quests[e.questId]) : String(e.questId || ''), x:issueText(e)}))
      .sort((a, b) => b.mine - a.mine); });
  const errs = $derived(E.filter(r => r.e.level === 'err').length);
</script>

<div class="cz-chk" class:hot={errs}>
  <b class="cap">{t('czChk')}<span>{E.length || '✓'}</span></b>
  {#each E as r}
    <button type="button" class:other={!r.mine} data-e={r.e.questId} onclick={() => issueChap(r.e.questId)}>
      <em class:e={r.e.level === 'err'}>{r.e.level === 'err' ? 'ERR' : 'WARN'}</em><span><b>{r.n}</b>{r.x}</span></button>
  {:else}<p class="ok">{t('q_clean')}</p>{/each}
</div>

<style>
  .cz-chk{position:absolute;z-index:4;left:20px;bottom:52px;width:min(520px,70%);max-height:60%;overflow:auto;padding:12px 14px;background:var(--plate);box-shadow:0 0 0 1px var(--line3),0 -14px 40px var(--sh);outline:1px dashed var(--line3);outline-offset:-6px;cursor:default}
  .cz-chk.hot{box-shadow:0 0 0 1px color-mix(in srgb,var(--bad) 55%,var(--line3)),0 -14px 40px var(--sh)}
  :global(.motion) .cz-chk{animation:chkIn .25s var(--ease) both}
  @keyframes chkIn{from{opacity:0;transform:translateY(6px)}}
  .cap{display:flex;align-items:center;gap:8px;margin-bottom:6px;font:700 8.5px/1 var(--f-mono);letter-spacing:.24em}
  .cap::before{content:"";width:7px;height:7px;background:var(--acc)}
  .cap span{margin-left:auto;font:400 18px/1 var(--f-serif);letter-spacing:0}
  button{display:flex;gap:8px;width:100%;padding:6px 0;border-top:1px solid var(--line);text-align:left;font:12px/1.5 var(--f-zh);color:var(--fg2)}
  button:hover{color:var(--fg)}
  button.other{opacity:.7}
  button span{min-width:0}
  button b{display:block;font-weight:600;color:var(--fg)}
  em{flex:none;align-self:start;margin-top:2px;padding:0 5px;font:700 8px/1.7 var(--f-mono);font-style:normal;letter-spacing:.14em;color:#fff;background:var(--warn)}
  em.e{background:var(--bad)}
  .ok{margin:0;padding:6px 0;border-top:1px solid var(--line);font:12px/1.5 var(--f-zh);color:var(--ok)}
</style>
