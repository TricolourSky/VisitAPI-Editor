<svelte:options runes />
<script>
  import Kick from './Kick.svelte';
  import { go } from '../../lib/shell.svelte.js';
  import { PAGES, PAGE_EN, secNo } from '../../lib/pages.js';
  import { t } from './copy.js';
</script>

{#snippet line(p)}
  <b>{secNo(p)}</b>
  <span class="mz-tl">{t('nav_' + p)}<small>{PAGE_EN[p]}</small><i></i>{#if p === 'about'}<span class="here">{t('mzHere')}</span>{:else}<span class="mz-go">{t('mzOpen')} →</span>{/if}</span>
  <span class="d">{t('mzD_' + p)}</span>
{/snippet}

<Kick main={t('mzToc')} cap="{PAGES.length} / {PAGES.length}" />
<ul class="mz-toc">
  {#each PAGES as p, i}
    <li style:animation-delay="{i * 55}ms">
      {#if p === 'about'}<div class="mz-row" aria-current="page">{@render line(p)}</div>
      {:else}<button class="mz-row" type="button" onclick={() => go(p)}>{@render line(p)}</button>{/if}
    </li>
  {/each}
</ul>

<style>
  .mz-toc{margin:0;padding:0;list-style:none}
  li{border-top:1px solid var(--line2)}
  .mz-row{display:grid;grid-template-columns:58px minmax(0,1fr);align-items:baseline;gap:2px 12px;width:100%;padding:12px 0 11px;text-align:left}
  .mz-row>b{grid-row:span 2;font:400 38px/.9 var(--f-serif);color:var(--fg)}
  .mz-tl{display:flex;align-items:baseline;gap:8px;min-width:0;font:600 15px/1.2 var(--f-zhs);letter-spacing:.14em;color:var(--fg);transition:color .2s}
  .mz-tl small{font:600 8px/1 var(--f-mono);letter-spacing:.22em;color:var(--fg3)}
  .mz-tl i{flex:1;align-self:center;min-width:20px;border-bottom:1px dotted var(--fg3);transform:translateY(3px)}
  .mz-go{font:600 11px/1 var(--f-zh);letter-spacing:0;color:var(--acc-hi);white-space:nowrap}
  .here{padding:3px 7px;background:var(--acc-fill);font:700 10px/1 var(--f-zh);letter-spacing:0;color:var(--acc-ink);white-space:nowrap}
  .d{font:12px/1.6 var(--f-zh);color:var(--fg3)}
  button.mz-row:hover .mz-tl{color:var(--acc-hi)}
  :global(.motion) li{animation:mzIn .5s var(--ease) backwards}
  @keyframes mzIn{from{opacity:0;transform:translateY(8px)}}
</style>
