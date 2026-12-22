<script>
  let { value = '', set, ph = '', cls = '', one = false, tag = 'p', ...rest } = $props();
  let el = $state();
  $effect(() => { const v = value ?? ''; if (el && document.activeElement !== el && el.textContent !== v) el.textContent = v; });
  const leave = () => { const v = value ?? ''; if (el.textContent !== v) el.textContent = v; };
  const key = e => { if (one && e.key === 'Enter'){ e.preventDefault(); el.blur(); } };
</script>

<svelte:element this={tag} bind:this={el} class="ed {cls}" contenteditable="plaintext-only" spellcheck="false" role="textbox" tabindex="0" aria-label={ph}
  aria-multiline={!one} data-ph={ph} oninput={() => set(el.textContent)} onkeydown={key} onblur={leave} {...rest}></svelte:element>

<style>
  .ed{outline:0;min-height:1.5em;white-space:pre-wrap;word-break:break-word;cursor:text}
  .ed:empty::before{content:attr(data-ph);color:var(--fg3);pointer-events:none}
  .ed:focus{background:color-mix(in srgb,var(--acc) 6%,transparent);box-shadow:0 1px 0 var(--acc)}
</style>
