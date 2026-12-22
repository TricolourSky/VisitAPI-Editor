<script>
  import { untrack } from 'svelte';

  let { get, set, min = 0, max = undefined, step = 1, label = '', wide = false } = $props();
  const v0 = untrack(() => get());
  const done = e => { set(e.currentTarget.value); e.currentTarget.value = String(get()); };
</script>

<input class="as-num" class:wide type="number" {min} {max} {step} value={v0} aria-label={label} oninput={e => set(e.currentTarget.value)} onchange={done} />

<style>
  .as-num{width:84px;height:34px;padding:0 10px;border:0;box-shadow:inset 0 0 0 1px var(--line3);background:var(--plate);font:500 14px/1 var(--f-mono);color:var(--fg);outline:0}
  .as-num.wide{width:140px}
  .as-num:focus{box-shadow:inset 0 0 0 1px var(--acc)}
</style>
