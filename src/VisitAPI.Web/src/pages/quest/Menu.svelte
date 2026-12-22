<script>
  import { M, closeMenu } from './menu.svelte.js';
  import AdvPanel from './AdvPanel.svelte';
  import { t } from './copy.js';

  let { at } = $props();
</script>

{#if M.at === at}
  {#if M.adv}<AdvPanel rows={M.adv} />
  {:else}
    <div class="wm" role="group" aria-label={M.title || undefined}>
      {#if M.title}<span class="wm-t">{M.title}</span>{/if}
      {#each M.items as it}
        {#if it.h}<span class="wm-h" class:warn={it.warn}>{it.h}</span>
        {:else}<button type="button" data-a={it.a} class:risky={it.risky} aria-pressed={it.a === M.cur} title={it.d || undefined} onclick={() => M.pick?.(it.a)}>{it.n}</button>{/if}
      {/each}
      <button class="wm-x" type="button" aria-label={t('close')} onclick={closeMenu}>×</button>
    </div>
  {/if}
{/if}

<style>
  .wm{position:relative;display:flex;flex-wrap:wrap;gap:4px;margin:8px 0 4px;padding:8px 34px 8px 8px;max-height:300px;overflow-y:auto;background:var(--ink2);font-style:normal;letter-spacing:0}
  :global(.motion) .wm{animation:wmIn .25s var(--ease) both}
  @keyframes wmIn{from{opacity:0;transform:translateY(-4px)}}
  .wm-t{flex-basis:100%;margin-bottom:2px;font:600 12px/1.4 var(--f-zh);color:var(--fg2)}
  .wm-h{flex-basis:100%;margin-top:6px;font:600 11px/1.4 var(--f-zh);color:var(--fg3)}
  .wm-h.warn{color:var(--warn)}
  .wm button{max-width:100%;height:26px;padding:0 9px;background:var(--plate);box-shadow:inset 0 0 0 1px var(--line2);font:600 11.5px/1 var(--f-zh);color:var(--fg);
    white-space:nowrap;overflow:hidden;text-overflow:ellipsis}
  .wm button:hover,.wm button[aria-pressed="true"]{color:var(--acc-hi);box-shadow:inset 0 0 0 1px var(--acc)}
  .wm button[aria-pressed="true"]{background:color-mix(in srgb,var(--acc) 8%,var(--plate))}
  .wm button.risky{color:var(--warn)}
  .wm .wm-x{position:absolute;right:6px;top:6px;width:24px;height:24px;padding:0;background:none;box-shadow:none;font:400 16px/1 var(--f-ui);color:var(--fg3)}
  .wm .wm-x:hover{color:var(--bad);box-shadow:none}
</style>
