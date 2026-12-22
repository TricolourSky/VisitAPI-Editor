<script>
  import { untrack } from 'svelte';
  import { PK, plateOf, packsLoad, modsLoad, toggleCard, closeCard, samePath } from './pack.svelte.js';
  import { Q } from '../quest/index.js';
  import { modLib } from '../mods/modlib.svelte.js';
  import { shell } from '../../lib/shell.svelte.js';
  import LibSheet from './LibSheet.svelte';
  import { pt } from './copy.js';

  let { kind } = $props();
  const p = $derived(plateOf(kind));
  $effect(() => { if (kind !== 'pack') return; const d = Q.db?.dir; untrack(() => { if (!PK.pack || (d && !samePath(d, PK.pack.cur))) packsLoad(); }); });
  $effect(() => { if (kind !== 'mod') return; modLib.gen; untrack(modsLoad); });
  $effect(() => { shell.page; untrack(closeCard); });
</script>

<div class="pl">
  <button class="plate" class:on={PK.open === kind} class:none={!p.wait && !p.name} type="button" title={p.bad ? pt('pk_load_bad', p.bad) : p.path || null}
    aria-expanded={PK.open === kind} data-plate={kind} onclick={() => toggleCard(kind)}>
    <svg class="fd" viewBox="0 0 16 16" aria-hidden="true"><path d="M2 3.5h4l1.5 2H14v7H2z"/></svg>
    <span class="tx"><small>{p.small}{#if p.code}<i>{p.code}</i>{/if}</small><b>{p.wait ? ' ' : p.name || pt(p.bad ? 'pk_unread' : 'pk_none')}</b></span>
    <svg class="cv" viewBox="0 0 12 12" aria-hidden="true"><path d="M3 4.5l3 3 3-3"/></svg>
  </button>
  {#if PK.open === kind}<LibSheet {kind} />{/if}
</div>

<style>
  .pl{position:relative;flex:none;-webkit-app-region:no-drag;app-region:no-drag}
  .plate{display:flex;align-items:center;gap:9px;width:170px;height:40px;padding:0 10px 0 11px;background:var(--nametag);box-shadow:inset 0 0 0 1px var(--navy);
    color:var(--navy);text-align:left;white-space:nowrap;-webkit-app-region:no-drag;app-region:no-drag;transition:box-shadow .2s,color .2s}
  .plate:hover,.plate.on{box-shadow:inset 0 0 0 2px var(--acc);color:var(--acc-hi)}
  .fd{flex:none;width:16px;height:16px;fill:none;stroke:currentColor;stroke-width:1.4}
  .tx{display:flex;flex-direction:column;gap:5px;min-width:0;flex:1}
  .tx small{font:600 9px/1 var(--f-zh);letter-spacing:.18em;color:var(--fg2);overflow:hidden;text-overflow:ellipsis}
  .tx small i{margin-left:6px;font:600 7.5px/1 var(--f-mono);font-style:normal;letter-spacing:.22em;opacity:.8}
  .tx b{font:600 14px/1 var(--f-serif);letter-spacing:.1em;overflow:hidden;text-overflow:ellipsis}
  .plate.none .tx b{font:700 13px/1 var(--f-zh);letter-spacing:.08em;color:var(--warn)}
  .cv{flex:none;width:10px;height:10px;fill:none;stroke:currentColor;stroke-width:1.6}
  @media (max-width:1700px){.plate{width:auto;max-width:170px;gap:7px;padding:0 9px}.tx small{display:none}}
</style>
