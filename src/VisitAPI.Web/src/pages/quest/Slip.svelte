<script>
  import { Q, qname, issueText } from '../../shared/quest/index.js';
  import { pick } from './page.svelte.js';
  import { t } from './copy.js';

  const iss = $derived.by(() => { Q.rev; return (Q.db.issues || []).map(e => ({e, text:issueText(e),
    who:e.questId && Q.db.quests[e.questId] ? qname(Q.db.quests[e.questId]) : e.questId || '—'})); });
</script>

<div class="wo-slip">
  <b class:ok={!iss.length}>{t('woInspect')}<span>{iss.length || '✓'}</span></b>
  {#each iss as {e, text, who}}
    <button type="button" data-e={e.questId || ''} onclick={() => { if (Q.db.quests[e.questId]) pick(e.questId); }}>
      <em class:w={e.level !== 'err'}>{e.level === 'err' ? 'ERR' : 'WARN'}</em><span>{text}</span><small>{who}{e.questId ? ' · ' + e.questId.slice(-4) : ''}</small>
    </button>
  {:else}<span class="none">{t('q_clean')}</span>{/each}
</div>

<style>
  .wo-slip{position:absolute;z-index:4;left:24px;bottom:56px;width:min(520px,64%);max-height:56%;overflow:auto;padding:12px 14px;background:var(--plate);box-shadow:0 0 0 1px var(--line3),0 -14px 40px var(--sh);outline:1px dashed var(--line3);outline-offset:-6px;cursor:default}
  :global(.motion) .wo-slip{animation:slipIn .25s var(--ease) both}
  @keyframes slipIn{from{opacity:0;transform:translateY(6px)}}
  .wo-slip>b{display:flex;align-items:center;gap:8px;margin-bottom:8px;font:700 8.5px/1 var(--f-mono);letter-spacing:.24em}
  .wo-slip>b span{margin-left:auto;font:400 18px/1 var(--f-serif);letter-spacing:0}
  .wo-slip>b.ok span{color:var(--ok)}
  button{display:grid;grid-template-columns:auto 1fr;gap:4px 8px;width:100%;padding:7px 0;text-align:left;border-top:1px solid var(--line)}
  button:hover span{color:var(--fg)}
  em{font:700 8px/1.6 var(--f-mono);font-style:normal;letter-spacing:.14em;padding:0 5px;color:#fff;background:var(--bad);align-self:start}
  em.w{background:var(--warn)}
  button span{font:12px/1.5 var(--f-zh);color:var(--fg2);word-break:break-word}
  small{grid-column:2;font:500 10px/1 var(--f-mono);color:var(--fg3)}
  .none{font:12px/1.5 var(--f-zh);color:var(--ok)}
</style>
