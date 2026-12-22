<script>
  import { Q, dig } from '../../shared/quest/index.js';
  import { tokUrl } from '../../lib/api.js';
  import { dragCard } from '../../shared/items/items.svelte.js';
  import { GP, closeImg, imgSet, questImageRef } from './img.svelte.js';
  import Hint from './Hint.svelte';
  import { t, th } from './copy.js';

  let { page = 'quest' } = $props();
  let card = $state(), inp = $state(), at = $state(null), custom = $state('');
  const show = $derived(GP.open && GP.at === page);
  const D = $derived(Q.imgs);
  const cur = $derived((Q.rev, dig(Q.db?.quests?.[GP.id] || {}, GP.field) || ''));
  const sec = $derived(GP.cat === 'mod' ? D?.mod || {} : D?.spt || {});
  const files = $derived((sec.files || []).filter(f => !GP.q || f.toLowerCase().includes(GP.q.toLowerCase())));
  const label = f => { const i = f.indexOf('/'); if (i < 0) return f; const r = f.slice(0, i);
    return (r === 'icon' ? t('q_img_r_icon') : r === 'chapters_icon' ? t('q_img_r_chicon') : r) + '/' + f.slice(i + 1); };
  const src = (s, f) => tokUrl('/qimg', {src:s, name:f});
  $effect(() => { if (show){ custom = cur; queueMicrotask(() => inp?.focus()); } });
  const grab = e => dragCard(e, card, p => { at = p; });
</script>

<svelte:window onkeydown={e => { if (show && e.key === 'Escape') closeImg(); }} />
{#if show}
  <div class="gpk" bind:this={card} role="dialog" aria-label={t(GP.field === 'image' ? 'q_img_title' : 'q_chap_icon')} style:left={at ? at.x + 'px' : null} style:top={at ? at.y + 'px' : null}>
    <!-- svelte-ignore a11y_no_static_element_interactions -->
    <header class="gpk-hd" onpointerdown={grab}>
      <b><i></i>IMAGES</b><span>{t(GP.field === 'image' ? 'q_img_title' : 'q_chap_icon')}</span>
      <input bind:this={inp} bind:value={GP.q} placeholder={t('q_img_search')} aria-label={t('q_img_search')} spellcheck="false" />
      <button class="gpk-x" type="button" aria-label={t('close')} onclick={closeImg}><svg viewBox="0 0 11 11" aria-hidden="true"><path d="M1.5 1.5l8 8M9.5 1.5l-8 8"/></svg></button>
    </header>
    <div class="gpk-body">
      <nav class="gpk-cats">
        <button type="button" data-c="spt" aria-pressed={GP.cat === 'spt'} onclick={() => { GP.cat = 'spt'; }}>{t('q_img_spt')}<em>{D?.spt?.files?.length ?? ''}</em></button>
        <button type="button" data-c="mod" aria-pressed={GP.cat === 'mod'} onclick={() => { GP.cat = 'mod'; }}>{D?.mod?.name || t('q_img_mod')}<em>{D?.mod?.files?.length ?? ''}</em></button>
        <button type="button" data-c="custom" aria-pressed={GP.cat === 'custom'} onclick={() => { GP.cat = 'custom'; }}>{t('q_img_custom')}</button>
        <button type="button" data-c="none" onclick={() => imgSet('')}>{t('q_img_none')}</button>
      </nav>
      <div class="gpk-list">
        {#if GP.cat === 'custom'}
          <div class="impane">
            <p class="imwarn">{@html t('q_img_ownwarn')}</p>
            <h4>{t('q_img_custom')}</h4>
            <p><Hint k="q_img_custom" /></p>
            <input id="gpCustom" bind:value={custom} placeholder="/files/quest/icon/myquest.png" spellcheck="false" onkeydown={e => { if (e.key === 'Enter') imgSet(custom.trim()); }} />
            <button class="use" type="button" data-use onclick={() => imgSet(custom.trim())}>{t('q_img_use')}</button>
          </div>
        {:else if !D}<p class="imempty" class:bad={GP.err}>{GP.err || t('q_img_loading')}</p>
        {:else if !files.length}<p class="imempty">{@html (sec.files || []).length ? t('q_img_nohit') : th('q_img_empty', sec.dir || '—')}</p>
        {:else}
          {#if GP.cat === 'mod' && !sec.registers}<p class="imwarn">{@html th('q_img_noreg', sec.name || '?')}</p>{/if}
          <div class="imgrid">
            {#each files as f (f)}
              {@const ok = f.split('.').length === 2}
              <button class="imcell" class:bad={!ok} type="button" data-pick={f} aria-pressed={cur === questImageRef(f)} title={ok ? f : t('q_img_dot')} onclick={() => imgSet(questImageRef(f))}>
                <img loading="lazy" src={src(GP.cat, f)} alt="" /><span>{label(f)}</span></button>
            {/each}
          </div>
        {/if}
      </div>
    </div>
    <footer class="gpk-ft">{GP.cat === 'mod' || GP.cat === 'spt' ? sec.dir || '' : ''}</footer>
  </div>
{/if}

<style>
  .gpk{position:absolute;z-index:30;right:48px;top:26px;width:min(860px,calc(100% - 32px));height:min(620px,calc(100% - 44px));display:grid;grid-template-rows:auto minmax(0,1fr) auto;
    background:var(--plate);box-shadow:0 0 0 1px var(--line3),0 30px 70px var(--sh)}
  :global(.motion) .gpk{animation:gpkIn .35s var(--ease) both}
  @keyframes gpkIn{from{opacity:0;transform:translateY(-8px)}}
  .gpk-hd{display:flex;align-items:center;gap:12px;height:46px;padding:0 6px 0 14px;background:var(--tag);color:var(--tag-ink);cursor:move;user-select:none;touch-action:none}
  .gpk-hd b{display:flex;align-items:center;gap:7px;font:700 9px/1 var(--f-mono);letter-spacing:.24em}
  .gpk-hd b i{width:7px;height:7px;background:var(--acc)}
  .gpk-hd span{font:600 13.5px/1 var(--f-zhs);letter-spacing:.14em;white-space:nowrap}
  .gpk-hd input{flex:1;min-width:80px;height:30px;padding:0 10px;background:var(--plate);border:0;color:var(--fg);font:12.5px/1 var(--f-ui);outline:none;cursor:text}
  .gpk-x{width:30px;height:30px;display:grid;place-items:center;opacity:.75}
  .gpk-x:hover{opacity:1}
  .gpk-x svg{width:11px;height:11px;stroke:currentColor;fill:none;stroke-width:1.4}
  .gpk-body{display:grid;grid-template-columns:190px minmax(0,1fr);min-height:0}
  .gpk-cats{padding:8px 0;border-right:1px solid var(--line2);background:color-mix(in srgb,var(--nametag) 22%,var(--plate))}
  .gpk-cats button{display:flex;align-items:baseline;gap:8px;width:100%;padding:8px 14px;text-align:left;font:12.5px/1.35 var(--f-zh);color:var(--fg2)}
  .gpk-cats button em{margin-left:auto;font:500 10px/1 var(--f-mono);font-style:normal;opacity:.6}
  .gpk-cats button:hover{color:var(--acc-hi)}
  .gpk-cats button[aria-pressed="true"]{background:var(--tag);color:var(--tag-ink)}
  .gpk-list{overflow-y:auto}
  .imgrid{display:grid;grid-template-columns:repeat(auto-fill,minmax(128px,1fr));gap:10px;padding:12px}
  .imcell{position:relative;display:block;padding:0;background:var(--ink2);text-align:left;box-shadow:0 0 0 1px var(--line2)}
  .imcell img{display:block;width:100%;aspect-ratio:16/9;object-fit:cover;background:repeating-linear-gradient(135deg,var(--ink2) 0 6px,var(--plate) 6px 12px)}
  .imcell span{display:block;padding:5px 6px;font:9.5px/1.35 var(--f-mono);color:var(--fg3);overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
  .imcell:hover{box-shadow:0 0 0 2px var(--acc)}
  .imcell[aria-pressed="true"]{box-shadow:0 0 0 2px var(--acc)}
  .imcell[aria-pressed="true"] span{background:var(--acc-fill);color:var(--acc-ink)}
  .imcell.bad{opacity:.45}
  .imcell.bad span{color:var(--bad)}
  .imempty{margin:0;padding:18px;font:12px/1.8 var(--f-zh);color:var(--fg3)}
  .imempty.bad{color:var(--bad)}
  .imwarn{margin:12px 12px 0;padding:8px 10px;border-left:3px solid var(--warn);background:color-mix(in srgb,var(--warn) 8%,transparent);font:12px/1.7 var(--f-zh);color:var(--fg)}
  .impane{display:grid;gap:10px;padding:4px 18px 18px;max-width:640px}
  .impane .imwarn{margin:12px 0 0}
  .impane h4{margin:6px 0 0;font:600 14px/1 var(--f-zhs);letter-spacing:.2em}
  .impane p{margin:0}
  .impane input{height:32px;padding:0 10px;background:var(--paper);border:1px solid var(--line2);font:12.5px/1 var(--f-mono);color:var(--fg);outline:none}
  .impane input:focus{border-color:var(--acc)}
  .use{justify-self:start;height:30px;padding:0 14px;background:var(--tag);color:var(--tag-ink);font:600 12px/1 var(--f-zh)}
  .gpk :global(code){font:11px/1.4 var(--f-mono);background:var(--ink2);padding:0 4px}
  .gpk-ft{min-height:30px;padding:8px 16px;border-top:1px solid var(--line2);font:500 10px/1.3 var(--f-mono);color:var(--fg3);word-break:break-all}
</style>
