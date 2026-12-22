<script>
  import { esc } from '../lib/dlg.js';
  import { dlg, roSay } from '../lib/dialogue.svelte.js';

  let { get, set, ph = '', cls = '', label = '' } = $props();
  let editing = $state(false), el = $state();
  const rich = s => esc(s).replace(/\{playerName\}/g, '<span class="tk">{playerName}</span>').replace(/\[([^\]]*)\]/g, '<span class="sd">[$1]</span>');
  function start(){
    if (dlg.conv){ roSay(); return; }   /* 4.1.6 的预览只能看：点台词不进编辑，说一声 */
    editing = true;
    queueMicrotask(() => { if (!el) return; el.focus(); const r = document.createRange(); r.selectNodeContents(el); r.collapse(false); getSelection().removeAllRanges(); getSelection().addRange(r); });
  }
  const key = e => { if (e.key === 'Enter'){ e.preventDefault(); el.blur(); } };
</script>

{#if editing}
  <div class="{cls} ed" contenteditable="plaintext-only" role="textbox" tabindex="0" aria-label={label} spellcheck="false" data-ph={ph}
    bind:this={el} bind:textContent={get, set} onblur={() => { editing = false; }} onkeydown={key}></div>
{:else}
  <div class="{cls} ed" role="textbox" tabindex="0" aria-label={label} data-ph={ph} onfocus={start}>{@html rich(get())}</div>
{/if}

<style>
  .ed{outline:none;cursor:text;min-width:2em}
  .ed:empty::before{content:attr(data-ph);opacity:.4;pointer-events:none}
  .ed:focus{box-shadow:inset 2px 0 0 var(--acc)}
  .ed :global(.tk){color:#c6d2ff;background:rgba(var(--acc-rgb),.32);padding:0 4px;font:500 .85em var(--f-mono);font-style:normal}
  :global(:root[data-skin="crimson"]) .ed :global(.tk){color:#ffc4cc}
  .ed :global(.sd){color:rgba(236,238,242,.6);font-style:italic}
</style>
