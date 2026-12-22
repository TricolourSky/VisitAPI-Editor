<script>
  import Card from './Card.svelte';
  import { cloth } from './cloth.svelte.js';
  import { BDIR, BPARTS, bad, modName, pic, rows } from './rules.js';
  import { t } from './copy.js';

  const list = $derived(rows(cloth.wear, cloth.tab, cloth.q));
  const any = $derived(rows(cloth.wear, cloth.tab, '').length);
  const gap = $derived(list.filter(w => !pic(cloth.bd.previews, w.parts[cloth.tab], w)).length);
  const esc = s => String(s).replace(/[&<>"']/g, c => '&#' + c.charCodeAt(0) + ';');
  const part = k => t('frP_' + k);
</script>

<aside class="fr-book" aria-label={t('frBook')}>
  <div class="fr-bk"><b>{t('frBook')}</b><small>{t('frBookSub')}</small><span title={cloth.bd.dir}>MOD · {modName(cloth.bd.dir)}</span></div>
  <div class="fr-tabs" role="tablist">
    {#each BPARTS as k (k)}
      <button class="fr-tab" type="button" role="tab" data-tab={k} aria-selected={cloth.tab === k} onclick={() => { cloth.tab = k; }}>
        {part(k)}<small>{rows(cloth.wear, k, cloth.q).length}</small>{#if bad(cloth.file, cloth.wear, k)}<i></i>{/if}</button>
    {/each}
  </div>
  <label class="fr-find"><svg viewBox="0 0 16 16" aria-hidden="true"><circle cx="7" cy="7" r="4.6"/><path d="M10.4 10.4 14 14"/></svg>
    <input type="search" bind:value={cloth.q} placeholder={t('frFind')} aria-label={t('frFind')} autocomplete="off" spellcheck="false" /></label>
  <div class="fr-cards" role="tabpanel">
    {#if !list.length}
      <div class="fr-empty"><b>{t(any ? 'frNoHit' : 'frEmptyT')}</b>
        {#if !any}<span>{t('frEmptyD', part(cloth.tab))}</span><small>{t('frEmptyX', BDIR[cloth.tab])}</small>{/if}</div>
    {:else}
      <h4>{t('frMine', part(cloth.tab))}<u>{list.length}</u></h4>
      {#each list as w (w.key)}<Card {w} />{/each}
      {#if gap}<p class="fr-hint">{@html t('frPrevHint', gap, esc(cloth.bd.previewDir || ''))}</p>{/if}
    {/if}
  </div>
</aside>

<style>
  .fr-book{display:flex;flex-direction:column;min-height:0;border-left:1px solid var(--line2);background:color-mix(in srgb,var(--plate) 72%,transparent)}
  .fr-bk{display:flex;align-items:center;gap:10px;padding:20px 18px 0}
  .fr-bk b{display:flex;align-items:center;gap:7px;font:700 8.5px/1 var(--f-mono);letter-spacing:.24em;white-space:nowrap}
  .fr-bk b::before{content:"";width:7px;height:7px;background:var(--acc)}
  .fr-bk small{font:500 11px/1 var(--f-zhs);letter-spacing:.24em;color:var(--fg2);white-space:nowrap}
  .fr-bk span{margin-left:auto;padding:4px 7px;box-shadow:inset 0 0 0 1px var(--line3);font:600 8.5px/1 var(--f-mono);letter-spacing:.14em;color:var(--fg2);white-space:nowrap;overflow:hidden;text-overflow:ellipsis;min-width:0}
  .fr-tabs{display:flex;gap:3px;margin:14px 18px 0;border-bottom:1px solid var(--line3)}
  .fr-tab{position:relative;flex:1;display:grid;justify-items:center;gap:5px;height:48px;padding-top:9px;background:color-mix(in srgb,var(--ink2) 80%,transparent);font:600 12.5px/1 var(--f-zhs);color:var(--fg2);transition:background .2s,color .2s}
  .fr-tab:hover{color:var(--fg)}
  .fr-tab small{font:600 8.5px/1 var(--f-mono);color:var(--fg3)}
  .fr-tab[aria-selected="true"]{background:var(--plate);color:var(--fg);box-shadow:0 -2px 0 var(--acc) inset,1px 0 0 var(--line3),-1px 0 0 var(--line3)}
  .fr-tab i{position:absolute;right:7px;top:7px;width:7px;height:7px;border-radius:50%;background:var(--bad)}
  .fr-find{display:flex;align-items:center;gap:8px;margin:14px 18px 0;height:34px;padding:0 10px;box-shadow:inset 0 0 0 1px var(--line3);background:var(--plate)}
  .fr-find:focus-within{box-shadow:inset 0 0 0 1px var(--acc)}
  .fr-find svg{width:14px;height:14px;fill:none;stroke:var(--fg3);stroke-width:1.5}
  .fr-find input{flex:1;min-width:0;border:0;background:none;outline:0;font:12.5px/1 var(--f-ui);color:var(--fg)}
  .fr-cards{flex:1;min-height:0;overflow:auto;display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:16px;align-content:start;padding:16px 18px 24px}
  .fr-cards h4{grid-column:1/-1;display:flex;align-items:baseline;gap:10px;margin:0;font:600 12px/1 var(--f-zhs);letter-spacing:.24em;color:var(--fg2)}
  .fr-cards h4 u{text-decoration:none;font:600 9px/1 var(--f-mono);letter-spacing:.1em;color:var(--fg3)}
  .fr-empty{grid-column:1/-1;display:grid;justify-items:center;gap:8px;padding:46px 10px;text-align:center}
  .fr-empty b{font:600 16px/1.3 var(--f-zhs);letter-spacing:.2em;color:var(--fg2)}
  .fr-empty span{font:12.5px/1.6 var(--f-zh);color:var(--fg3)}
  .fr-empty small{max-width:300px;font:11.5px/1.7 var(--f-zh);color:var(--fg3)}
  .fr-hint{grid-column:1/-1;margin:6px 0 0;padding:12px 14px;border-top:1px dashed var(--line3);font:11.5px/1.85 var(--f-zh);color:var(--fg3)}
  .fr-hint :global(b){font-weight:700;color:var(--fg2)}
  .fr-hint :global(code){padding:1px 5px;background:var(--ink2);font:500 10.5px/1.6 var(--f-mono);color:var(--fg);word-break:break-all}
  @media (max-width:1180px){.fr-book{border-left:0;border-top:1px solid var(--line2)}.fr-cards{overflow:visible}}
</style>
