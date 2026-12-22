<script>
  import { untrack } from 'svelte';
  import { isCoord } from '../../lib/trig.js';

  let { value, set, ok = isCoord, bad = false, ph = '', label = '', name = '' } = $props();
  const show = v => v == null ? '' : String(v);
  let text = $state(untrack(() => show(value))), off = $state(false);
  $effect(() => { const v = value; untrack(() => { if ((text.trim() === '' ? null : Number(text)) !== v){ text = show(v); off = false; } }); });
  function type(e){
    text = e.currentTarget.value;
    const s = text.trim();
    if (s === ''){ off = false; set(null); } else if (ok(s)){ off = false; set(Number(s)); } else off = true;
  }
</script>

<input class="hn-inp mono" class:bad={off || bad} value={text} oninput={type} placeholder={ph} aria-label={label || ph} data-f={name} spellcheck="false" inputmode="decimal" />
