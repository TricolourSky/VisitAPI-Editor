<script>
  import { Q, load, chapters, subConds, qlangs, qlangLabel } from '../../shared/quest/index.js';
  import ItemPicker from '../../shared/items/ItemPicker.svelte';
  import { acts } from '../../lib/shell.svelte.js';
  import { dlg } from '../../lib/dialogue.svelte.js';
  import { M, closeMenu, toggle } from '../quest/menu.svelte.js';
  import { libReload } from '../quest/page.svelte.js';
  import RootPane from '../quest/RootPane.svelte';
  import ImgPick from '../quest/ImgPick.svelte';
  import Icons from './Icons.svelte';
  import Proof from './Proof.svelte';
  import Flow from './Flow.svelte';
  import { C, curChap, newChapter, chapSave, chDlgOpen, chIssues } from './chap.svelte.js';
  import { barDrag } from './pan.svelte.js';
  import { t } from './copy.js';

  let { hidden } = $props();
  let pg = $state(), body = $state();
  const cur = $derived(Q.db?.ok ? curChap() : null);
  const ch = $derived((Q.rev, cur ? Q.db.quests[cur] : null));
  $effect(() => { cur; C.step = null; if (body) body.scrollTop = 0; });

  const dirty = () => Q.dirty || (!!ch && dlg.dirty && chDlgOpen(ch));
  const foot = () => {
    if (!Q.db?.ok) return '';
    const L = (Q.rev, chapters());
    return t('czFoot', L.length, L.reduce((n, c) => n + subConds(Q.db.quests[c]).length, 0), chIssues().length)
      + (dirty() ? ' · ' + t('unsaved') : Q.said ? ' · ' + t(Q.said) : '');
  };
  acts.chapter = {save:chapSave, dirty, plate:'pack', foot, reload:libReload};
  $effect(() => { if (!hidden && !Q.db) load(); });
  const esc = e => { if (hidden || e.key !== 'Escape') return; if (M.at) closeMenu(); else if (C.step) C.step = null; };
  const vdrag = e => barDrag(e, pg, '.cz-edit', 420, 320, w => { C.split = w; });
</script>

<svelte:window onkeydown={esc} />
<section class="page pc" class:full={!Q.db?.ok} {hidden} bind:this={pg} aria-label={t('nav_chapter')}>
  {#if !Q.db}<p class="cz-wait">{t('q_load')}</p>
  {:else if !Q.db.ok}<div class="cz-full"><RootPane /></div>
  {:else}
    <div class="cz-edit" style:flex-basis={C.split ? C.split + 'px' : null}>
      <div class="cz-states" role="group" aria-label={t('ch_sim_tip')}>
        {#each [0, 1, 2] as s}<button class="st" class:on={C.st === s} type="button" data-cst={s} aria-pressed={C.st === s} title={t('ch_sim_tip')} onclick={() => { C.st = s; }}>{t('q_prev_st' + s)}</button>{/each}
        <span class="sp"></span><span class="cap">{t('czPreview')}</span>
        <div class="seg" role="group" aria-label={t('q_contentlang')} title={t('q_contentlang')}>
          {#each qlangs() as l}<button type="button" data-l={l} aria-pressed={Q.lang === l} onclick={() => { Q.lang = l; }}>{qlangLabel(l)}</button>{/each}
        </div>
      </div>
      <div class="cz-tool">
        <Icons />
        <div class="cz-cbody" bind:this={body}>
          {#if ch}<Proof {ch} />
          {:else}
            <div class="cz-blank">
              <small>{t('czChap')}</small><h3>{t('ch_empty')}</h3><p>{t('ch_empty_note')}</p>
              <button class="pbtn ink" type="button" id="cNewIn" aria-expanded={M.at === 'c:new'} onclick={() => toggle('c:new', () => newChapter('c:new'))}>{t('ch_new')}</button>
            </div>
          {/if}
        </div>
      </div>
    </div>
    <!-- svelte-ignore a11y_no_static_element_interactions -->
    <div class="vsplit" title={t('czDragV')} onpointerdown={vdrag}></div>
    <Flow {ch} />
  {/if}
  <ItemPicker page="chapter" />
  <ImgPick page="chapter" />
</section>

<style>
  .pc{display:flex;align-items:stretch;padding:0;overflow:hidden}
  .pc.full{display:grid;grid-template-rows:minmax(0,1fr)}
  .cz-full{min-height:0;display:grid}
  .cz-wait{flex:1;margin:40px;font:13px/1.6 var(--f-zh);color:var(--fg3)}
  .cz-edit{flex:0 0 54%;display:flex;flex-direction:column;min-width:0;min-height:0;padding:16px 20px 16px 24px}
  .cz-states{flex:none;display:flex;align-items:stretch;height:30px;background:var(--plate);box-shadow:inset 0 0 0 1px var(--line2)}
  .cz-states .st{position:relative;padding:0 14px;font:600 11.5px/1 var(--f-zh);letter-spacing:.08em;color:var(--fg2);white-space:nowrap;transition:background .15s,color .15s}
  .cz-states .st+.st::before{content:"";position:absolute;left:0;top:8px;bottom:8px;width:1px;background:var(--line2)}
  .cz-states .st:hover{color:var(--fg);background:var(--ink2)}
  .cz-states .st.on{background:var(--tag);color:var(--tag-ink)}
  .cz-states .st.on::before,.cz-states .st.on+.st::before{display:none}
  .sp{flex:1}
  .cap{align-self:center;margin-right:12px;font:600 8px/1 var(--f-mono);letter-spacing:.22em;color:var(--fg3);white-space:nowrap}
  .seg{align-self:center;display:flex;margin-right:4px;box-shadow:inset 0 0 0 1px var(--line3)}
  .seg button{height:22px;padding:0 9px;font:600 10px/1 var(--f-mono);letter-spacing:.1em;color:var(--fg2);transition:background .2s,color .2s}
  .seg button[aria-pressed="true"]{background:var(--tag);color:var(--tag-ink)}
  .seg button:not([aria-pressed="true"]):hover{color:var(--acc-hi)}
  .cz-tool{--p2:color-mix(in srgb,var(--ink2) 55%,var(--plate));flex:1;min-height:0;display:flex;margin-top:4px;background:var(--plate);box-shadow:0 0 0 1px var(--line2),0 14px 34px var(--sh);outline:1px dashed var(--line3);outline-offset:-6px;overflow:hidden}
  .cz-cbody{flex:1;min-width:0;overflow:auto}
  .cz-blank{padding:26px 28px}
  .cz-blank small{display:block;font:700 8.5px/1 var(--f-mono);letter-spacing:.3em;color:var(--fg3)}
  .cz-blank h3{margin:14px 0 0;font:600 24px/1.3 var(--f-zhs);letter-spacing:.12em;color:var(--fg)}
  .cz-blank p{margin:14px 0 20px;font:13px/1.85 var(--f-zh);color:var(--fg2)}
  .vsplit{flex:none;width:10px;display:grid;place-items:center;cursor:ew-resize;touch-action:none}
  .vsplit::after{content:"";width:8px;height:56px;box-shadow:0 2px 6px var(--sh);transition:filter .2s;
    background:repeating-linear-gradient(180deg,transparent 0 3px,var(--slate) 3px 5px) 2px 0/1px 100% no-repeat,repeating-linear-gradient(180deg,transparent 0 3px,var(--slate) 3px 5px) 5px 0/1px 100% no-repeat,var(--strap)}
  .vsplit:hover::after{filter:brightness(1.5)}
  @media (max-width:1180px){.pc{flex-direction:column;overflow:auto}.cz-edit{flex:none;min-height:640px}.vsplit{display:none}}
  @media (max-width:860px){.cz-edit{padding:12px}.cz-states{overflow-x:auto}.cap{display:none}}
</style>
