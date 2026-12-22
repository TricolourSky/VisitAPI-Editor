<script>
  import { Q, qloc, visOf, inGrp, condLabel, objRowView, setObjText, necToggle, rowMenu, askDesc } from '../../shared/quest/index.js';
  import { M, ui, toggle } from './menu.svelte.js';
  import Menu from './Menu.svelte';
  import Editable from './Editable.svelte';
  import { kindCode } from './kinds.js';
  import { t } from './copy.js';

  let { q, c, i } = $props();
  const at = $derived('obj:' + i);
  const V = $derived.by(() => {
    Q.rev; Q.lang;
    return {...objRowView(q, c), nc:c.showCounter === false,
      talk:c.id ? qloc(c.id + ' talk') : '', note:c.questNoteId ? qloc(c.questNoteId) : null, grp:inGrp(q, c), nvis:visOf(c).length,
      under:c.parentId ? condLabel(q, c.parentId) : ''};
  });
  const write = v => setObjText(c, v);
</script>

<div class="wo-row goal" class:opt={V.opt}>
  <span class="ty" title={V.o.kind}>{kindCode(V.o.kind)}</span>
  {#if V.hd}<button class="tt ro" type="button" data-hdesc={i} title={t('q_hd_title_d')} onclick={() => askDesc(ui(at), c)}>{V.title}</button>
  {:else if c.id}<Editable cls="tt" value={V.txt} set={write} one ph={V.o.text} data-lockey={c.id} />
  {:else}<span class="tt">{V.txt}</span>{/if}
  {#if V.talk}<span class="tg" title={V.talk}>{t('q_tag_talk')}</span>{/if}
  {#if V.after}<span class="tg" title={t('q_vis_d')}>{V.after}{V.nvis > 1 ? ' +' + (V.nvis - 1) : ''}</span>{/if}
  {#if V.note != null}<span class="tg" title={V.note}>{t('q_tag_cnote')}</span>{/if}
  {#if V.grp}<span class="tg" title={t('q_grp_d')}>{t('q_tag_grp')}</span>{/if}
  <span class="rt">
    {#if V.top}<span class="am" title={t('q_opt_top_d')}>{t('q_opt_top')}</span>
    {:else if V.under}<span class="pg" title={t('q_opt_under_d')}>{t('q_opt_under', V.under.slice(0, 10))}</span>{/if}
    <span class="bar" class:off={V.nc}></span><span class="pg num">{V.nc ? t('q_nocounter') : '0 / ' + V.o.value}</span>
    <button class="wo-op" class:opt={V.opt} type="button" data-nec={i} title={t('ch_nec_tip')} onclick={() => necToggle(ui(at), q, i)}>{t(V.opt ? 'ch_optional' : 'ch_main')}</button>
    <button class="dots" type="button" data-menu="obj" data-i={i} aria-label={t('q_m_row')} aria-expanded={M.at === at} onclick={() => toggle(at, () => rowMenu(ui(at), q, 'obj', i))}>⋮</button>
  </span>
  {#if V.desc}<small class="odesc">{V.desc}</small>{/if}
</div>
<Menu {at} />

<style>
  .wo-row{position:relative;display:flex;flex-wrap:wrap;align-items:center;gap:6px 10px;margin:0 0 2px;padding:8px 11px 8px 14px;background:color-mix(in srgb,var(--ink2) 55%,var(--plate));box-shadow:inset 0 0 0 1px var(--line)}
  .wo-row::before{content:"";position:absolute;left:0;top:0;bottom:0;width:3px;background:var(--acc)}
  .wo-row:hover{background:var(--ink2)}
  .ty{flex:none;padding:3px 6px;box-shadow:inset 0 0 0 1px var(--fg2);font:700 8.5px/1 var(--f-mono);letter-spacing:.14em;color:var(--fg)}
  .opt .ty{box-shadow:inset 0 0 0 1px var(--line3);color:var(--fg2)}
  .opt::before{background:var(--line3)}
  .wo-row :global(.tt){flex:1 1 auto;min-width:0;font:12.5px/1.5 var(--f-zh);color:var(--fg)}
  .tt.ro{text-align:left;cursor:pointer;border-bottom:1px dotted var(--fg3)}
  .tt.ro:hover{color:var(--acc-hi)}
  .tg{padding:2px 6px;background:var(--ink2);font:600 10.5px/1.3 var(--f-zh);color:var(--fg2);cursor:help}
  .rt{display:flex;align-items:center;gap:6px;margin-left:auto;white-space:nowrap}
  .pg{font:500 11px/1 var(--f-mono);color:var(--fg3)}
  .am{padding:3px 6px;background:color-mix(in srgb,var(--warn) 14%,transparent);font:600 10.5px/1 var(--f-zh);color:var(--warn)}
  .bar{width:140px;height:8px;background:var(--plate);box-shadow:inset 0 0 0 1px var(--line2)}
  .bar.off{opacity:.25}
  .num{min-width:46px;text-align:right;color:var(--fg2)}
  .wo-op{height:22px;padding:0 8px;box-shadow:inset 0 0 0 1px var(--line3);font:600 10.5px/1 var(--f-zh);color:var(--fg)}
  .wo-op.opt{background:var(--ink2);color:var(--fg2)}
  .wo-op:hover{color:var(--acc-hi);box-shadow:inset 0 0 0 1px var(--acc)}
  .dots{flex:none;width:24px;height:24px;font:700 14px/1 var(--f-ui);color:var(--fg2)}
  .dots:hover,.dots[aria-expanded="true"]{color:var(--acc-hi);background:var(--ink2)}
  .odesc{flex:1 0 100%;padding-left:14px;font:11.5px/1.5 var(--f-zh);color:var(--fg3)}
  @media (max-width:860px){.bar{width:80px}}
</style>
