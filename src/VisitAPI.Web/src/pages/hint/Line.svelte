<script>
  import Slip from './Slip.svelte';
  import { hs, add } from './hint.svelte.js';
  import { KIND_EN } from './rules.js';
  import { t } from './copy.js';

  let { kind } = $props();
  const list = $derived(hs.rows.filter(r => r.b.hint.kind === kind));
</script>

<section class="hn-line" data-line={kind} aria-label={t('hk_' + kind)}>
  <div class="hn-lab"><b>{t('hk_' + kind)}</b><em>{KIND_EN[kind]}</em><small>{t('hd_' + kind)}</small></div>
  <div class="hn-rope">
    {#each list as r, i (r.b._k)}<Slip {r} tilt={i % 3} />{/each}
    <button class="hn-add" type="button" data-add={kind} onclick={() => add(kind)}><i></i>{t('hnAdd')}</button>
  </div>
</section>

<style>
  .hn-line{display:grid;grid-template-columns:136px minmax(0,1fr);gap:0 12px;padding:8px 0 2px;border-top:1px solid var(--line)}
  .hn-lab{padding:10px 0 0 4px}
  .hn-lab b{display:block;font:600 15px/1.2 var(--f-zhs);letter-spacing:.22em;color:var(--fg)}
  :global(:root:lang(en)) .hn-lab b{letter-spacing:.03em}
  .hn-lab em{display:block;margin-top:7px;font:italic 400 13px/1 var(--f-serif);color:var(--fg3)}
  .hn-lab small{display:block;margin-top:8px;font:11px/1.5 var(--f-zh);color:var(--fg3)}
  .hn-rope{--rh:158px;position:relative;display:flex;flex-wrap:wrap;align-content:flex-start;gap:0 22px;min-height:var(--rh);padding:0 24px;
    background:linear-gradient(180deg,transparent 0 16px,var(--strap) 16px 18px,var(--slate) 18px 19px,transparent 19px) 0 0/100% var(--rh) repeat-y}
  .hn-rope::before,.hn-rope::after{content:"";position:absolute;top:9px;width:8px;height:17px;border:2px solid var(--slate)}
  .hn-rope::before{left:0;border-right:0}
  .hn-rope::after{right:0;border-left:0}
  .hn-add{position:relative;flex:none;width:204px;height:122px;margin:24px 0 12px;display:grid;place-items:center;outline:1px dashed var(--line3);outline-offset:-1px;
    font:600 12px/1 var(--f-zh);color:var(--fg3);transition:color .2s,outline-color .2s,background .2s}
  .hn-add:hover,.hn-add:focus-visible{color:var(--acc-hi);outline-color:var(--acc);background:rgba(var(--acc-rgb),.05)}
  .hn-add i{position:absolute;left:50%;top:-15px;width:12px;height:26px;margin-left:-6px;background:var(--ink3);box-shadow:inset 0 0 0 1px var(--line3)}
  @media (max-width:860px){.hn-line{grid-template-columns:minmax(0,1fr)}}
</style>
