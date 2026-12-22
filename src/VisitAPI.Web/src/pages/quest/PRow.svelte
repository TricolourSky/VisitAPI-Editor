<script>
  import Hint from './Hint.svelte';

  let { label, code = '', hint = '', sw = null, on = false, flip = null, extra = '', children } = $props();
</script>

<div class="wo-sw">
  <div class="lb"><b>{label}{#if code}<code>{code}</code>{/if}</b>{#if hint}<Hint k={hint} />{/if}</div>
  {#if sw}
    {#if extra}<span class="ex">{extra}</span>{/if}
    <button class="wo-tick" type="button" data-sw={sw} aria-pressed={on} aria-label={label} onclick={flip}><svg viewBox="0 0 16 16" aria-hidden="true"><path d="M3 8.5 6.5 12 13 4"/></svg></button>
  {:else}<div class="ct">{@render children?.()}</div>{/if}
</div>

<style>
  .wo-sw{display:flex;align-items:center;gap:16px;padding:12px 0;border-bottom:1px solid var(--line)}
  .lb{flex:1;min-width:0;display:grid;gap:4px}
  .lb b{font:600 13px/1.3 var(--f-zh);color:var(--fg)}
  .lb b code{margin-left:8px;font:500 10px/1 var(--f-mono);color:var(--fg3)}
  .ct{flex:0 1 auto;min-width:0;max-width:62%;display:flex;flex-wrap:wrap;justify-content:flex-end;align-items:center;gap:6px}
  .ex{font:600 11px/1 var(--f-zh);color:var(--fg3)}
  .wo-tick{flex:none;width:22px;height:22px;box-shadow:inset 0 0 0 1.5px var(--fg2);display:grid;place-items:center}
  .wo-tick:hover{box-shadow:inset 0 0 0 1.5px var(--acc)}
  .wo-tick svg{width:15px;height:15px;fill:none;stroke:var(--acc);stroke-width:2.4;stroke-linecap:round;stroke-linejoin:round;opacity:0;transform:scale(.6);transition:opacity .2s,transform .25s var(--ease)}
  .wo-tick[aria-pressed="true"] svg{opacity:1;transform:none}
  .ct :global(.pv){min-height:28px;padding:5px 10px;box-shadow:inset 0 0 0 1px var(--line3);font:600 12px/1.3 var(--f-zh);color:var(--fg);text-align:left}
  .ct :global(button.pv:hover){color:var(--acc-hi);box-shadow:inset 0 0 0 1px var(--acc)}
  .ct :global(.pv.ro){box-shadow:none;background:var(--ink2);font-weight:500}
  .ct :global(.pv.edit){min-width:220px;max-width:100%;font:12.5px/1.5 var(--f-zh);font-weight:400;background:var(--plate)}
</style>
