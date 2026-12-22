<script>
  import { Q, touch, dig, put, del, setQuestName, chFixed, chapters } from '../../shared/quest/index.js';
  import { tokUrl } from '../../lib/api.js';
  import { pad2 } from '../../lib/pages.js';
  import { openImg } from '../quest/img.svelte.js';
  import Editable from '../quest/Editable.svelte';
  import { C } from './chap.svelte.js';
  import { t } from './copy.js';

  let { ch } = $props();
  const qimg = n => `url("${tokUrl('/qimg', {name:n})}")`;
  const V = $derived.by(() => { Q.rev; Q.lang; const L = Q.db.locales[Q.lang] || {}, fixed = chFixed(ch._id);
    return {name:ch.name && Object.hasOwn(L, ch.name) ? L[ch.name] : ch.QuestName || '', no:pad2(chapters().indexOf(ch._id) + 1),
      icon:dig(ch, 'visitapi.icon') || '', img:ch.image || '', fixed, order:fixed ?? dig(ch, 'visitapi.order') ?? ''}; });
  const setName = v => setQuestName(ch, v);
  const setOrder = e => { const v = e.currentTarget.value.trim(); if (v === '' || !Number.isFinite(+v)) del(ch, 'visitapi.order'); else put(ch, 'visitapi.order', +v); touch(); };
</script>

<div class="cz-banner" class:img={V.img} style:background-image={V.img ? `linear-gradient(100deg,rgba(20,22,30,.82),rgba(20,22,30,.35)),${qimg(V.img)}` : null}>
  <button class="cz-ic" class:has={V.icon} type="button" data-chimg="visitapi.icon" title={t('q_chap_icon')} style:background-image={V.icon ? qimg(V.icon) : null}
    onclick={() => openImg('visitapi.icon', ch._id)}>{V.icon ? '' : t('czIcon')}</button>
  <div class="cz-bn"><small>{t('czChap')} · {V.no}</small>
    <Editable tag="h2" value={V.name} set={setName} one ph={t('czNamePh')} data-cf="name" /></div>
  <div class="cz-br">
    <span class="cz-state">{t('q_prev_st' + C.st)}</span>
    <label class="cz-ord" title={V.fixed != null ? t('ch_order_fixed', V.fixed) : t('ch_order_d')}>{t('ch_order')}
      <input type="number" step="1" data-corder value={V.order} placeholder="100" disabled={V.fixed != null} onchange={setOrder} /></label>
    <button class="cz-bbtn" type="button" data-chimg="image" title={t('q_look_hint')} onclick={() => openImg('image', ch._id)}>{t(V.img ? 'ch_banner_change' : 'ch_banner_pick')}</button>
  </div>
  {#if C.st !== 1}<span class="cz-stamp">{C.st === 2 ? 'COMPLETE' : 'LOCKED'}</span>{/if}
</div>

<style>
  .cz-banner{position:relative;display:grid;grid-template-columns:76px minmax(0,1fr) auto;align-items:center;gap:20px;min-height:132px;padding:18px 22px;overflow:hidden;
    background:repeating-linear-gradient(135deg,rgba(255,255,255,.05) 0 10px,transparent 10px 20px),linear-gradient(100deg,var(--char2),var(--navy) 70%,var(--char));color:var(--tag-ink)}
  .cz-banner.img{background-size:cover;background-position:center}
  .cz-banner::after{content:"1139 × 150";position:absolute;right:12px;bottom:8px;font:600 8px/1 var(--f-mono);letter-spacing:.2em;opacity:.45}
  .cz-ic{display:grid;place-items:center;width:76px;height:76px;padding:4px;white-space:pre-line;background:repeating-linear-gradient(135deg,rgba(255,255,255,.12) 0 5px,transparent 5px 10px);
    box-shadow:inset 0 0 0 1px rgba(255,255,255,.4);font:600 8px/1.3 var(--f-mono);letter-spacing:.14em;text-align:center;color:inherit;opacity:.9}
  .cz-ic.has{background-size:cover;background-position:center;opacity:1}
  .cz-ic:hover{box-shadow:inset 0 0 0 2px var(--acc)}
  .cz-bn{min-width:0}
  .cz-bn small{display:block;margin-bottom:8px;font:700 8.5px/1 var(--f-mono);letter-spacing:.3em;opacity:.7}
  .cz-bn :global(h2){margin:0;font:600 30px/1.2 var(--f-zhs);letter-spacing:.14em;color:var(--tag-ink)}
  .cz-bn :global(h2:focus){background:rgba(255,255,255,.08);box-shadow:0 1px 0 var(--tag-ink)}
  .cz-bn :global(h2:empty::before){color:rgba(255,255,255,.5)}
  .cz-br{display:grid;justify-items:end;gap:8px}
  .cz-state{padding:5px 10px;font:700 9px/1 var(--f-mono);letter-spacing:.2em;background:rgba(255,255,255,.14);box-shadow:inset 0 0 0 1px rgba(255,255,255,.4)}
  :global(.cz-proof.done) .cz-state{background:var(--ok);box-shadow:none}
  :global(.cz-proof.active) .cz-state{background:var(--acc-fill);box-shadow:none}
  .cz-ord{display:flex;align-items:center;gap:6px;font:600 8.5px/1 var(--f-mono);letter-spacing:.14em;opacity:.85}
  .cz-ord input{width:52px;height:24px;padding:0 6px;border:0;background:rgba(255,255,255,.12);box-shadow:inset 0 0 0 1px rgba(255,255,255,.35);color:var(--tag-ink);font:500 12px/1 var(--f-mono);outline:0}
  .cz-ord input:disabled{opacity:.6}
  .cz-bbtn{height:24px;padding:0 9px;box-shadow:inset 0 0 0 1px rgba(255,255,255,.5);font:600 11px/1 var(--f-zh);color:var(--tag-ink)}
  .cz-bbtn:hover{box-shadow:inset 0 0 0 1px var(--tag-ink)}
  .cz-stamp{position:absolute;left:46%;top:50%;padding:8px 16px;border:3px solid currentColor;font:700 15px/1 var(--f-mono);letter-spacing:.3em;transform:translate(-50%,-50%) rotate(-8deg);opacity:.8;pointer-events:none}
  :global(.cz-proof.done) .cz-stamp{color:#9fe0c0}
  :global(.cz-proof.locked) .cz-stamp{color:#fff}
  @media (max-width:860px){.cz-banner{grid-template-columns:56px minmax(0,1fr)}.cz-ic{width:56px;height:56px}.cz-br{grid-column:1/-1;justify-items:start;grid-auto-flow:column}}
</style>
