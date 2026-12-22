<script>
  import { hs } from './hint.svelte.js';
  import { pad2, secNo } from '../../lib/pages.js';
  import { t } from './copy.js';

  const bd = $derived(hs.bd), n = $derived(hs.rows.length), m = $derived(bd.files.length);
  const at = $derived(m ? bd.files.map(f => 'hints\\' + f.name).join(' · ') : 'hints\\' + bd.pack + '.hints');
</script>

<header class="hn-head">
  <div class="hn-who">
    <div class="hn-k"><span class="tag">SEC {secNo('hint')}</span><span class="tag-sub">HINTS · {t('hnSub')}</span></div>
    <h2>{t('nav_hint')}</h2>
    <p title={bd.dir}>{t('hnLede', at)}</p>
  </div>
  <div class="hn-sum"><small>{t('hnSum')}</small><b>{pad2(n)}</b><span>{m > 1 ? t('hnCountF', n, m) : t('hnCount', n)}</span></div>
</header>

<style>
  .hn-head{display:flex;align-items:stretch;gap:22px;margin-bottom:14px}
  .hn-who{flex:1;min-width:0;display:grid;gap:10px}
  .hn-k{display:flex;align-items:center}
  h2{margin:0;font:600 38px/1 var(--f-zhs);letter-spacing:.3em;color:var(--fg)}
  :global(:root:lang(en)) .hn-head h2{font:italic 400 48px/.9 var(--f-serif);letter-spacing:0}
  p{margin:0;font:12.5px/1.6 var(--f-zh);color:var(--fg2);overflow-wrap:anywhere}
  .hn-sum{flex:none;display:grid;align-content:space-between;justify-items:end;gap:6px;text-align:right}
  .hn-sum small{font:600 8.5px/1 var(--f-mono);letter-spacing:.18em;color:var(--fg3)}
  .hn-sum b{font:400 46px/.9 var(--f-serif);color:var(--fg)}
  .hn-sum span{font:500 11.5px/1.4 var(--f-mono);color:var(--fg2)}
  @media (max-width:860px){.hn-head{flex-wrap:wrap}.hn-sum{justify-items:start;text-align:left}}
</style>
