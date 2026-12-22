<script>
  import { t, has } from './copy.js';

  let { k } = $props();
  let open = $state(false);
</script>

<span class="hn">{t(k + '_d')}{#if has(k + '_x')}<button class="hn-q" type="button" aria-expanded={open} aria-label={t('qm_more')} title={t('qm_more')} onclick={() => { open = !open; }}>?</button>{/if}</span>
{#if open}<span class="hn-x">{@html t(k + '_x')}</span>{/if}

<style>
  .hn{font:12px/1.55 var(--f-zh);color:var(--fg3)}
  .hn-q{display:inline-grid;place-items:center;width:15px;height:15px;margin-left:6px;vertical-align:1px;border-radius:50%;box-shadow:inset 0 0 0 1px var(--fg3);font:700 9.5px/1 var(--f-ui);color:var(--fg2)}
  .hn-q:hover,.hn-q[aria-expanded="true"]{background:var(--tag);color:var(--tag-ink);box-shadow:none}
  .hn-x{display:block;margin-top:6px;padding:8px 10px;background:var(--ink2);font:11.5px/1.65 var(--f-zh);color:var(--fg2)}
  .hn-x :global(code){font:11px/1.4 var(--f-mono);color:var(--fg)}
</style>
