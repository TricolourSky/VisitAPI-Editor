<script>
  import { Q, qloc, qname, inGrp, condLabel, objRowView, setObjText, necToggle, rowMenu, askDesc } from '../../shared/quest/index.js';
  import { M, toggle } from '../quest/menu.svelte.js';
  import Menu from '../quest/Menu.svelte';
  import Editable from '../quest/Editable.svelte';
  import { cui } from './chap.svelte.js';
  import { t } from './copy.js';

  let { s, c, i, st } = $props();
  const at = $derived('c:obj:' + s._id + ':' + i);
  const V = $derived.by(() => {
    Q.rev; Q.lang;
    const v = objRowView(s, c);
    return {...v, small:[qname(s), v.o.kind + (v.o.value > 1 ? ' × ' + v.o.value : ''), ...(inGrp(s, c) ? [t('q_tag_grp')] : []),
      ...(c.id && qloc(c.id + ' talk') ? [t('q_tag_talk')] : []), ...(c.parentId ? [t('q_opt_under', condLabel(s, c.parentId))] : [])].join(' · ')};
  });
  const write = v => setObjText(c, v);
</script>

<div class="cz-ob {st}">
  <i class="tk"></i>
  <div class="tx">
    {#if V.hd}<button class="tt ro" type="button" data-chdesc="{s._id}|{i}" title={t('q_hd_title_d')} onclick={() => askDesc(cui(at), c)}>{V.title}</button>
    {:else if c.id}<Editable cls="tt" value={V.txt} set={write} one ph={V.o.text} data-lockey={c.id} />
    {:else}<span class="tt">{V.txt}</span>{/if}
    {#if V.desc}<span class="dsc">{V.desc}</span>{/if}
    <small>{V.small}</small>
    {#if V.after || V.top}<span class="tags">
      {#if V.after}<em class="chvis" title={t('q_vis_d')}>{V.after}</em>{/if}
      {#if V.top}<em class="chvis warn" title={t('q_opt_top_d')}>{t('q_opt_top')}</em>{/if}
    </span>{/if}
  </div>
  <span class="ct">{st === 'done' ? V.o.value : 0} / {V.o.value}</span>
  <button class="nec" class:opt={V.opt} type="button" data-cnec="{s._id}|{i}" title={t('ch_nec_tip')} onclick={() => necToggle(cui(at), s, i)}>{t(V.opt ? 'ch_optional' : 'ch_main')}</button>
  <button class="dots" type="button" data-cmenu="{s._id}|{i}" aria-label={t('q_m_row')} aria-expanded={M.at === at} onclick={() => toggle(at, () => rowMenu(cui(at), s, 'obj', i))}>⋮</button>
</div>
<div class="cz-om"><Menu {at} /></div>

<style>
  .cz-ob{position:relative;display:grid;grid-template-columns:15px minmax(0,1fr) auto auto auto;align-items:start;gap:4px 10px;margin:0 0 2px;padding:8px 11px 8px 14px;background:var(--p2);box-shadow:inset 0 0 0 1px var(--line)}
  .cz-ob::before{content:"";position:absolute;left:0;top:0;bottom:0;width:3px;background:var(--acc)}
  .cz-ob:hover{background:var(--ink2)}
  .done::before{background:var(--ok)}
  .tk{width:15px;height:15px;margin-top:3px;box-shadow:inset 0 0 0 1.5px var(--fg3)}
  .done .tk{background:var(--ok);box-shadow:none}
  .done .tk::after{content:"";display:block;width:5px;height:9px;margin:1px 0 0 5px;border:solid #fff;border-width:0 2px 2px 0;transform:rotate(45deg)}
  .tx{min-width:0;display:grid;gap:3px}
  .tx :global(.tt){font:13px/1.5 var(--f-zh);color:var(--fg)}
  .done .tx :global(.tt){color:var(--fg3);text-decoration:line-through}
  .now .tx :global(.tt){color:var(--acc-hi);font-weight:700}
  .wait{opacity:.55}
  .wait:hover,.wait:focus-within{opacity:1}
  .tt.ro{text-align:left;border-bottom:1px dotted var(--fg3)}
  .tt.ro:hover{color:var(--acc-hi)}
  .dsc{font:11.5px/1.5 var(--f-zh);color:var(--fg2)}
  .done .dsc{color:var(--fg3)}
  .tx small{font:500 10.5px/1.4 var(--f-zh);color:var(--fg3)}
  .tags{display:flex;flex-wrap:wrap;gap:4px}
  .chvis{padding:2px 6px;background:var(--ink2);font:600 10.5px/1.3 var(--f-zh);font-style:normal;color:var(--fg2);cursor:help}
  .chvis.warn{background:color-mix(in srgb,var(--warn) 14%,transparent);color:var(--warn)}
  .ct{margin-top:4px;font:500 10.5px/1 var(--f-mono);color:var(--fg3);white-space:nowrap}
  .nec{height:22px;padding:0 7px;box-shadow:inset 0 0 0 1px var(--line3);font:600 10.5px/1 var(--f-zh);color:var(--fg);white-space:nowrap}
  .nec.opt{background:var(--ink2);color:var(--fg2)}
  .nec:hover{color:var(--acc-hi);box-shadow:inset 0 0 0 1px var(--acc)}
  .dots{width:22px;height:22px;font:700 14px/1 var(--f-ui);color:var(--fg2)}
  .dots:hover,.dots[aria-expanded="true"]{color:var(--acc-hi);background:var(--ink2)}
  .cz-om{padding-left:14px}
</style>
