<script>
  import { Q, rootsLoad, setRoot, stayLib } from '../../shared/quest/index.js';
  import { rootLeaveAsk } from '../../shared/pack/pack.svelte.js';
  import { sayBox } from '../../lib/shell.svelte.js';
  import Form from './Form.svelte';
  import Hint from './Hint.svelte';
  import { t } from './copy.js';

  let typed = $state(null);
  $effect(() => { if (!Q.roots) rootsLoad(); });
  const R = $derived(Q.roots);
  const found = $derived(R?.found || []);
  const def = $derived.by(() => {
    if (!R?.eft) return '';
    const vs = found.find(x => /VisitAPI-Server/i.test(String(x.mod || '').split('/')[0]));
    return vs ? R.eft + '\\SPT_Runtime\\user\\mods\\' + String(vs.mod).split('/')[0] + '\\packs\\我的章节' : R.eft + '\\SPT_Runtime\\user\\mods\\我的任务\\db';
  });
  const use = async p => {
    const path = String(p || '').trim();
    if (!path || !await rootLeaveAsk(path)) return;
    const why = await setRoot(path);
    if (why) sayBox(why);
  };
</script>

<Form cap="REQUISITION" title={t('q_root_title')} tag="SETUP">
  <p class="note">{@html t('q_root_note')}</p>
  {#if Q.db?.error}<p class="bad">{t('q_load_fail', String(Q.db.error).slice(0, 160))}</p>{/if}
  {#if R?.current}<p class="cur">{t('q_root_cur', R.current)}</p>{/if}
  <h4>{t('q_root_found')}<em>{found.length}</em></h4>
  {#if !R}<p class="none">{t('q_load')}</p>
  {:else}
    {#each found as x}
      <div class="rr" class:has={x.hasQuests}><span class="k">{x.mod}</span><span class="p">{x.path}</span><em>{t(x.hasQuests ? 'q_root_has' : 'q_root_empty')}</em>
        <button type="button" data-pick={x.path} onclick={() => use(x.path)}>{t('q_root_use')}</button></div>
    {:else}<p class="none">{t('q_root_none')}</p>{/each}
  {/if}
  <h4>{t('q_root_manual')}</h4>
  <div class="rr in"><input id="qRootIn" value={typed ?? def} oninput={e => { typed = e.currentTarget.value; }} spellcheck="false" aria-label={t('q_root_manual')} />
    <button type="button" id="qRootGo" onclick={() => use(typed ?? def)}>{t('q_root_use')}</button></div>
  {#if Q.back}
    <div class="rr back"><span class="k">ESC</span><span class="p"><Hint k="q_root_cancel" /></span><button type="button" id="qRootCancel" onclick={stayLib}>{t('q_root_cancel')}</button></div>
  {/if}
</Form>

<style>
  .note{margin:16px 0 0;font:13px/1.85 var(--f-zh);color:var(--fg2)}
  .note :global(code){font:11.5px/1.4 var(--f-mono);background:var(--ink2);padding:0 4px}
  .bad{margin:12px 0 0;padding:8px 10px;border-left:2px solid var(--bad);color:var(--bad);font:12.5px/1.6 var(--f-zh)}
  .cur{margin:12px 0 0;font:500 11.5px/1.5 var(--f-mono);color:var(--fg3);word-break:break-all}
  h4{display:flex;align-items:center;gap:10px;margin:26px 0 8px;padding-bottom:6px;border-bottom:1px solid var(--line2);font:600 14px/1.3 var(--f-zhs);letter-spacing:.16em}
  h4 em{font:600 10px/1 var(--f-mono);font-style:normal;color:var(--fg3)}
  .rr{display:grid;grid-template-columns:auto minmax(0,1fr) auto auto;align-items:center;gap:12px;padding:9px 0;border-bottom:1px dashed var(--line2)}
  .rr .k{justify-self:start;padding:3px 7px;box-shadow:inset 0 0 0 1px var(--fg2);font:700 9px/1 var(--f-mono);letter-spacing:.08em}
  .rr.has .k{background:var(--tag);color:var(--tag-ink);box-shadow:none}
  .rr .p{min-width:0;font:12px/1.5 var(--f-mono);color:var(--fg2);word-break:break-all}
  .rr em{font:600 11px/1 var(--f-zh);font-style:normal;color:var(--fg3)}
  .rr button{height:30px;padding:0 14px;background:var(--tag);color:var(--tag-ink);font:600 12px/1 var(--f-zh);white-space:nowrap}
  .rr button:hover{filter:brightness(1.15)}
  .rr.in{grid-template-columns:minmax(0,1fr) auto}
  .rr.in input{height:32px;padding:0 10px;background:var(--paper);border:1px solid var(--line2);font:12px/1 var(--f-mono);color:var(--fg);outline:none}
  .rr.in input:focus{border-color:var(--acc)}
  .rr.back{grid-template-columns:auto minmax(0,1fr) auto}
  .rr.back button{background:none;color:var(--fg);box-shadow:inset 0 0 0 1px var(--line3)}
  .none{margin:0;font:12.5px/1.6 var(--f-zh);color:var(--fg3)}
  @media (max-width:860px){.rr{grid-template-columns:minmax(0,1fr) auto}.rr .k,.rr em{display:none}}
</style>
