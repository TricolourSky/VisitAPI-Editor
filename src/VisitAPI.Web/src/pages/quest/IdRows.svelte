<script>
  import { rowMenu, addMenu } from '../../shared/quest/index.js';
  import { M, ui, toggle } from './menu.svelte.js';
  import Menu from './Menu.svelte';
  import { t } from './copy.js';

  let { q, title, note, warn = '', rows, kind, add, addT } = $props();
</script>

<h5 class="ids">{title}<em>{rows.length}</em>
  <button class="ad" type="button" data-add={add} aria-expanded={M.at === add} onclick={() => toggle(add, () => addMenu(ui(add), q, add))}>{addT}</button></h5>
<Menu at={add} />
<p class="tn">{note}</p>
{#if warn}<p class="tn warn">{warn}</p>{/if}
{#each rows as r, i}
  <div class="ir"><span class="ty">{r.tag}</span><span class="tt">{r.label}</span>
    <button class="dots" type="button" data-menu={kind} data-i={i} aria-label={t('q_m_row')} aria-expanded={M.at === kind + ':' + i} onclick={() => toggle(kind + ':' + i, () => rowMenu(ui(kind + ':' + i), q, kind, i))}>⋮</button></div>
  <Menu at={kind + ':' + i} />
{/each}

<style>
  .ids{display:flex;align-items:center;gap:10px;margin:18px 0 4px;font:600 12.5px/1 var(--f-zhs);letter-spacing:.16em;color:var(--fg)}
  .ids em{font:600 10px/1 var(--f-mono);font-style:normal;color:var(--fg3)}
  .ad{margin-left:auto;height:24px;padding:0 9px;box-shadow:inset 0 0 0 1px var(--line3);font:600 11px/1 var(--f-zh);letter-spacing:0;color:var(--fg)}
  .ad:hover,.ad[aria-expanded="true"]{color:var(--acc-hi);box-shadow:inset 0 0 0 1px var(--acc)}
  .tn{margin:0 0 6px;font:12px/1.55 var(--f-zh);color:var(--fg3)}
  .tn.warn{color:var(--warn)}
  .ir{display:grid;grid-template-columns:70px minmax(0,1fr) auto;align-items:center;gap:10px;padding:7px 0;border-bottom:1px dashed var(--line2)}
  .ty{justify-self:start;padding:3px 6px;box-shadow:inset 0 0 0 1px var(--fg2);font:600 10px/1 var(--f-zh);color:var(--fg)}
  .tt{font:12.5px/1.5 var(--f-zh);color:var(--fg)}
  .dots{width:24px;height:24px;font:700 14px/1 var(--f-ui);color:var(--fg2)}
  .dots:hover,.dots[aria-expanded="true"]{color:var(--acc-hi);background:var(--ink2)}
</style>
