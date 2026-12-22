<script>
  import { Q, chapters, qname, dig } from '../../shared/quest/index.js';
  import { tokUrl } from '../../lib/api.js';
  import { pad2 } from '../../lib/pages.js';
  import { curChap, pickChap } from './chap.svelte.js';
  import { t } from './copy.js';

  const qimg = n => `url("${tokUrl('/qimg', {name:n})}")`;
  const V = $derived.by(() => { Q.rev; Q.lang;
    const bad = new Set((Q.db.issues || []).filter(e => e.level === 'err').map(e => e.questId));
    return chapters().map((id, i) => ({id, n:qname(Q.db.quests[id]), no:pad2(i + 1), icon:dig(Q.db.quests[id], 'visitapi.icon') || '', bad:bad.has(id)})); });
  const cur = $derived(curChap());
</script>

<div class="cz-icons" aria-label={t('nav_chapter')}>
  {#each V as c (c.id)}
    <button class="cz-tile" class:has={c.icon} type="button" data-cz-ch={c.id} aria-current={c.id === cur} title={c.n} style:background-image={c.icon ? qimg(c.icon) : null} onclick={() => pickChap(c.id)}>
      {#if !c.icon}{c.no}{/if}{#if c.bad}<i></i>{/if}</button>
  {/each}
</div>

<style>
  .cz-icons{flex:0 0 64px;display:flex;flex-direction:column;gap:6px;padding:10px 8px;overflow:auto;background:var(--p2);border-right:1px solid var(--line)}
  .cz-tile{position:relative;flex:none;width:48px;height:48px;display:grid;place-items:center;background:var(--plate);box-shadow:inset 0 0 0 1px var(--line2);font:400 16px/1 var(--f-serif);color:var(--fg3);
    background-image:repeating-linear-gradient(135deg,rgba(48,63,104,.06) 0 4px,transparent 4px 10px);transition:box-shadow .15s}
  .cz-tile.has{background-size:cover;background-position:center}
  .cz-tile:hover{box-shadow:inset 0 0 0 1px var(--fg3)}
  .cz-tile[aria-current="true"]{box-shadow:inset 0 0 0 2px var(--acc);color:var(--acc-hi);font-weight:600}
  .cz-tile i{position:absolute;right:3px;top:3px;width:7px;height:7px;border-radius:50%;background:var(--bad)}
</style>
