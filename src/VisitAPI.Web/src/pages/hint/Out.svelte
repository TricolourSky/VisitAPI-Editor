<script>
  import { post } from '../../lib/api.js';
  import { hs } from './hint.svelte.js';
  import { missing, plain } from './rules.js';
  import { sayOf } from './words.js';
  import { t } from './copy.js';

  let { b } = $props();
  const say = $derived(sayOf(hs.bd, b.hint));
  let out = $state(null), old = $state(false), n = 0;
  $effect(() => {
    const body = plain({type:'hint', raw:b.raw, hint:b.hint}), my = ++n, ms = n > 1 ? 300 : 0;
    const got = r => { if (my === n){ out = r; old = false; } };
    old = true;
    const T = setTimeout(() => post('/api/hints/render', JSON.parse(body)).then(got, e => got({ok:false, lines:[], why:t('hnRawFail', String(e.message || e).slice(0, 120))})), ms);
    return () => clearTimeout(T);
  });
</script>

<p class="hn-say {say[1] === 'ok' ? '' : 'warn'}" data-say={say[1]}>{say[1] === 'ok' ? '✔' : '⚠'} {say[0]}</p>
<h5>{t('hnRaw')}</h5>
<pre class:old data-raw={out && !old ? (out.ok ? 'ok' : 'bad') : ''}>{out ? out.lines.join('\n') : '…'}</pre>
{#if out && !old && !out.ok && out.why && !missing(b.hint).length}<p class="hn-note red" data-raw-why>{out.why}</p>{/if}

<style>
  h5{margin:14px 0 6px;font:600 11px/1.2 var(--f-zh);letter-spacing:.06em;color:var(--fg3)}
  pre{margin:0;padding:8px 10px;background:var(--ink2);box-shadow:inset 0 0 0 1px var(--line2);font:500 11px/1.6 var(--f-mono);color:var(--fg2);white-space:pre-wrap;word-break:break-all;transition:opacity .2s}
  pre.old{opacity:.55}
</style>
