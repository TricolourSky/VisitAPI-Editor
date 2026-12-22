<script>
  import { cloth, back, lookUrl } from './cloth.svelte.js';
  import { BDEPS, bad, cus, pic, slotOf, stateOf, wname } from './rules.js';
  import { ui } from '../../lib/prefs.svelte.js';
  import { t, tZh } from './copy.js';

  let { k } = $props();
  const f = $derived(cloth.file), st = $derived(stateOf(f, cloth.wear, k));
  const c = $derived(cus(f, cloth.wear, k)), n = $derived(Object.keys(slotOf(f, k)).length);
  const other = $derived(st === 'bad' ? BDEPS.flat().find(x => x !== k && bad(f, cloth.wear, x)) || '' : '');
  const p = $derived(c ? pic(cloth.bd.previews, c.id, c.w) : '');
  const open = () => { cloth.tab = k; };
</script>

<!-- svelte-ignore a11y_click_events_have_key_events, a11y_no_static_element_interactions -->
<div class="fr-sw {st}" class:on={cloth.tab === k} data-part={k} onclick={open}>
  <div class="fr-swi">
    <div class="fr-swh"><b>{k.toUpperCase()}</b><small>{tZh('frP_' + k)}</small>
      <em class="fr-st">{st === 'own' ? t('frYoursB') : st === 'bad' ? t('frBadB') : n ? t('frDefBadge', n) : t('frDefBadge0')}</em></div>
    <i class="fr-mix"></i>
    <div class="fr-swb">
      <div class="fr-swt">
        {#if c}<p class="fr-nm">{wname(c.w, ui.lang)}</p><code>{c.id}</code>
        {:else}<p class="fr-nm">{t('frDef')}</p><code>{n ? t('frDefMix', n) : t('frDefMixN')}</code>{/if}
        <p class="fr-why">{st === 'bad' ? t('frBadWith', t('frP_' + other)) : t(st === 'own' ? 'frYours' : 'frKeep')}</p>
      </div>
      {#if p}<img src={lookUrl(p)} alt="" title={t('frPicFrom', p)} />{/if}
    </div>
    <div class="fr-acts">
      {#if c}<button type="button" data-act="back" data-tour="b_def" onclick={e => { e.stopPropagation(); back(k); }}>{t('frBack')}</button>{/if}
      <button type="button" data-act="pick" onclick={open}>{t(c ? 'frChange' : 'frPick')}</button>
    </div>
  </div>
</div>

<style>
  .fr-sw{width:min(100%,336px);container-type:inline-size;filter:drop-shadow(0 8px 14px var(--sh));cursor:pointer}
  .fr-swi{position:relative;padding:20px 18px 18px;background:var(--plate);
    -webkit-mask:conic-gradient(from 135deg at top,#0000,#000 1deg 89deg,#0000 90deg) top/14px 51% repeat-x,conic-gradient(from -45deg at bottom,#0000,#000 1deg 89deg,#0000 90deg) bottom/14px 51% repeat-x;
    mask:conic-gradient(from 135deg at top,#0000,#000 1deg 89deg,#0000 90deg) top/14px 51% repeat-x,conic-gradient(from -45deg at bottom,#0000,#000 1deg 89deg,#0000 90deg) bottom/14px 51% repeat-x}
  .fr-sw.on .fr-swi{background:color-mix(in srgb,var(--acc) 5%,var(--plate))}
  .fr-swh{display:flex;align-items:center;gap:8px;margin-bottom:10px}
  .fr-swh b{font:700 8.5px/1 var(--f-mono);letter-spacing:.24em;color:var(--fg)}
  .fr-swh small{font:600 12px/1 var(--f-zhs);letter-spacing:.2em;color:var(--fg2)}
  .fr-st{margin-left:auto;padding:4px 7px;font:700 9.5px/1 var(--f-zh);font-style:normal;letter-spacing:.06em;box-shadow:inset 0 0 0 1px var(--line3);color:var(--fg2);white-space:nowrap}
  .fr-sw.own .fr-st{background:var(--acc);box-shadow:none;color:var(--acc-ink)}
  .fr-sw.bad .fr-st{background:var(--bad);box-shadow:none;color:#fff}
  .fr-mix{display:block;height:12px;margin:2px 0 10px;background:repeating-linear-gradient(90deg,var(--stitch) 0 6px,var(--peri) 6px 9px,var(--nametag) 9px 15px,var(--slate) 15px 17px)}
  .fr-sw.own .fr-mix{background:var(--acc)}
  .fr-sw.bad .fr-mix{background:repeating-linear-gradient(135deg,var(--bad) 0 5px,transparent 5px 9px)}
  .fr-swb{display:flex;align-items:flex-start;gap:12px}
  .fr-swt{flex:1;min-width:0}
  .fr-swb img{flex:none;width:56px;height:70px;object-fit:contain;background:repeating-linear-gradient(135deg,var(--ink2) 0 6px,var(--plate) 6px 12px);box-shadow:inset 0 0 0 1px var(--line2)}
  @container (max-width:300px){.fr-swb img{display:none}}
  .fr-nm{margin:0;font:600 14px/1.35 var(--f-zh);color:var(--fg);overflow-wrap:anywhere}
  .fr-sw code{display:block;margin-top:4px;font:500 10.5px/1.3 var(--f-mono);color:var(--fg3);overflow-wrap:anywhere}
  .fr-why{margin:8px 0 0;font:12px/1.5 var(--f-zh);color:var(--fg3)}
  .fr-sw.bad .fr-why{color:var(--bad)}
  .fr-acts{display:flex;gap:6px;margin-top:12px}
  .fr-acts button{height:28px;padding:0 10px;box-shadow:inset 0 0 0 1px var(--line3);font:600 11.5px/1 var(--f-zh);color:var(--fg);transition:box-shadow .2s,color .2s}
  .fr-acts button:hover{color:var(--acc-hi);box-shadow:inset 0 0 0 1px var(--acc)}
</style>
