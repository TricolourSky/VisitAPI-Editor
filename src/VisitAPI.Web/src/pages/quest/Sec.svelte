<script>
  import Menu from './Menu.svelte';
  import { M } from './menu.svelte.js';
  import { foldGet, foldSet } from './fold.js';

  let { title, code = '', count = null, add = null, addT = '', at = null, fold = null, open = true, tour = undefined, children } = $props();
  let over = $state({});
  const isOpen = $derived(fold ? (over[fold] ?? foldGet(fold) ?? open) : true);
  const flip = () => { const v = !isOpen; foldSet(fold, v); over[fold] = v; };
</script>

<section class="wo-sec" class:shut={!isOpen}>
  <h4 data-sec={at || fold || ''}>
    {#if fold}<button class="fd" type="button" aria-expanded={isOpen} onclick={flip}><i class="chev"></i>{title}</button>
    {:else}<span class="nm">{title}</span>{/if}
    {#if code}<s>{code}</s>{/if}{#if count != null}<u class:n0={!count}>{count}</u>{/if}
    {#if add && isOpen}<button class="ad" type="button" data-add={at} data-tour={tour} aria-expanded={M.at === at} onclick={add}>{addT}</button>{/if}
  </h4>
  {#if isOpen}
    <div class="sb">
      {#if at}<Menu {at} />{/if}
      {@render children?.()}
    </div>
  {/if}
</section>

<style>
  .wo-sec{margin-top:2px}
  h4{display:flex;align-items:center;gap:8px;margin:0;padding:12px 14px 6px;font:700 9.5px/1 var(--f-mono);letter-spacing:.2em;color:var(--acc-hi);text-transform:uppercase}
  .nm::before,.fd::before{content:"/ "}
  .fd{display:flex;align-items:center;gap:7px;font:inherit;letter-spacing:inherit;color:inherit;text-transform:inherit}
  .fd .chev{width:7px;height:8px;color:var(--fg3);transform:rotate(90deg);transition:transform .2s}
  .shut .fd .chev{transform:none}
  .fd:hover .chev{color:var(--acc)}
  s{text-decoration:none;font:500 8.5px/1 var(--f-mono);letter-spacing:.22em;color:var(--fg3)}
  u{text-decoration:none;padding:1px 5px;box-shadow:inset 0 0 0 1px var(--line2);font:600 9px/1.5 var(--f-mono);letter-spacing:.08em;color:var(--fg3)}
  u.n0{opacity:.5}
  .ad{margin-left:auto;padding:4px 8px;font:600 10px/1 var(--f-mono);letter-spacing:.08em;color:var(--fg3);text-transform:none;transition:background .15s,color .15s}
  .ad:hover,.ad[aria-expanded="true"]{background:var(--tag);color:var(--tag-ink)}
  .sb{padding:0 14px}
  :global(:root:lang(en)) h4{letter-spacing:.12em}
</style>
