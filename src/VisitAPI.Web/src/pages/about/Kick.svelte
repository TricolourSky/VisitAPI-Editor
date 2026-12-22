<script>
  let { main, cap = '', top = false } = $props();
</script>

<p class="mz-kick" class:top>{main}{#if cap}<small>{cap}</small>{/if}</p>

<style>
  .mz-kick{display:flex;align-items:center;gap:8px;margin:0 0 12px;font:700 8.5px/1 var(--f-mono);letter-spacing:.26em;color:var(--fg)}
  .mz-kick::before{content:"";flex:none;width:7px;height:7px;background:var(--acc)}
  .mz-kick small{font:500 11px/1 var(--f-zhs);letter-spacing:.24em;color:var(--fg2)}
  .top{margin-top:28px}
</style>
