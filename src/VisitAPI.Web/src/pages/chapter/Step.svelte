<script>
  import { Q, qname, qmap, qtrader, subConds, newSub, qt } from '../../shared/quest/index.js';
  import { dlg, openFile } from '../../lib/dialogue.svelte.js';
  import { nodeOrder } from '../../lib/dlgedit.js';
  import { sayBox, toast } from '../../lib/shell.svelte.js';
  import { STEP_KINDS, STEP_SIZE, stepForm, stepEnds, stepApply } from './step.js';
  import { C, chDlgFile, chDlgOpen, chAddon } from './chap.svelte.js';
  import { t } from './copy.js';

  let { ch } = $props();
  let busy = $state(false);
  const S = $derived(C.step);
  const qs = $derived.by(() => { Q.rev; Q.lang; return subConds(ch).map(c => Q.db.quests[c.target]).filter(Boolean).map(s => ({v:s._id, n:qname(s)})); });
  const tn = $derived(qtrader(ch.traderId) || '');
  const needDlg = $derived(S?.k === 'wait' || S?.k === 'talk');
  const open = $derived(chDlgOpen(ch));
  const addon = $derived.by(() => { Q.rev; return chAddon(ch); });
  const nodes = $derived(open && needDlg ? nodeOrder(dlg.doc) : []);
  const ends = $derived(open && needDlg && S.node ? stepEnds(dlg.doc, S.node).map((e, j) => ({v:j, n:`<${e.n}> ${String(e.o.t || '').slice(0, 18)}`})) : []);

  function kind(k){
    if (k === 'raw'){ C.step = null; newSub(ch); return; }
    C.step = stepForm(ch, k);
  }
  function setNode(v){ C.step.node = v; const E = v && dlg.doc ? stepEnds(dlg.doc, v) : []; C.step.end = E.length - 1; }
  async function openIt(){ try { await openFile(chDlgFile(ch)); } catch (e){ toast(qt('ch_flow_open', chDlgFile(ch)) + ': ' + e.message, 'bad'); } }
  async function go(){
    if (busy) return; busy = true;
    try {
      const why = await stepApply(ch, $state.snapshot(C.step));
      if (why === null){ C.step = null; toast(qt('st_done'), 'ok'); }
      else if (why) await sayBox(why);
    } finally { busy = false; }
  }
</script>

<div class="cz-step" role="group" aria-label={t('st_btn')} data-step={S?.k || 'kinds'}>
  {#if !S}<!-- 关闭中：面板由上一层收走 -->
  {:else if !S.k}
    <b class="cap">{t('st_title')}</b>
    <div class="kinds">
      {#each STEP_KINDS as k}<button type="button" data-sk={k} disabled={addon && (k === 'wait' || k === 'talk')} onclick={() => kind(k)}><b>{t('st_k_' + k)}</b><span>{t('st_k_' + k + '_d')}</span></button>{/each}
    </div>
    {#if addon}<p class="hint addon" data-saddon>{t('st_addon')}</p>{/if}
  {:else if needDlg && addon}
    <b class="cap">{t('st_k_' + S.k)}</b>
    <p class="hint" data-saddon>{t('st_addon')}</p>
    <div class="go"><button class="pbtn" type="button" data-sback onclick={() => { C.step = {k:''}; }}>{t('m_trig_back')}</button></div>
  {:else if needDlg && !open}
    <b class="cap">{t('st_k_' + S.k)}</b>
    <p class="hint">{t(ch.traderId ? 'st_need_dlg' : 'st_need_trader')}</p>
    <div class="go">
      {#if ch.traderId}<button class="pbtn ink" type="button" data-sopen onclick={openIt}>{t('ch_flow_open', chDlgFile(ch))}</button>{/if}
      <button class="pbtn" type="button" data-sback onclick={() => { C.step = {k:''}; }}>{t('m_trig_back')}</button>
    </div>
  {:else}
    <b class="cap">{t('st_k_' + S.k)}</b>
    {#if S.k === 'visit' || S.k === 'transit'}
      <label class="fld"><i>{t('st_into')}</i><select data-s="into" bind:value={C.step.into}>{#each qs as o}<option value={o.v}>{o.n}</option>{/each}</select></label>
    {:else}
      <label class="fld"><i>{t('st_after')}</i><select data-s="after" bind:value={C.step.after}>{#each qs as o}<option value={o.v}>{o.n}</option>{/each}</select></label>
    {/if}
    {#if S.k === 'visit'}
      <label class="fld"><i>{t('m_tr_paste')}</i><input class="mono" data-s="f11" bind:value={C.step.f11} placeholder="(213.88, -37.21, -270.83)  location=Shoreline" spellcheck="false" /></label>
      <label class="fld"><i>{t('st_text')}</i><input data-s="text" bind:value={C.step.text} placeholder={t('st_visit_text')} /></label>
      <label class="fld"><i>{t('st_size')}</i><select data-s="size" bind:value={C.step.size}>{#each Object.keys(STEP_SIZE) as k}<option value={k}>{t('st_size_' + k)}</option>{/each}</select></label>
    {:else if S.k === 'wait'}
      <label class="fld"><i>{t('st_min')}</i><input data-s="min" bind:value={C.step.min} placeholder="60" inputmode="numeric" /></label>
    {:else if S.k === 'talk'}
      <label class="fld"><i>{t('st_name')}</i><input data-s="name" bind:value={C.step.name} placeholder={t('st_talk_name', tn)} /></label>
    {:else if S.k === 'transit'}
      <label class="fld"><i>{t('st_map')}</i><select data-s="map" bind:value={C.step.map}>{#each Q.db.exits || [] as e}<option value={e.map}>{qmap(e.id)}</option>{/each}</select></label>
      <label class="fld"><i>{t('st_text')}</i><input data-s="text" bind:value={C.step.text} placeholder={t('st_transit_text', '…')} /></label>
    {/if}
    {#if needDlg}
      <label class="fld"><i>{t('st_node')}</i><select data-s="node" value={S.node} onchange={e => setNode(e.currentTarget.value)}>
        <option value="">{t('st_node_new')}</option>{#each nodes as n}<option value={n}>&lt;{n}&gt;</option>{/each}</select></label>
      {#if ends.length}<label class="fld"><i>{t('st_end')}</i><select data-s="end" bind:value={C.step.end}>{#each ends as o}<option value={o.v}>{o.n}</option>{/each}</select></label>{/if}
    {/if}
    <b class="cap will">{t('st_will')}</b>
    <p class="hint">{t('st_will_' + S.k)}</p>
    {#if needDlg}<p class="hint no50">{t('q_no50', t(S.k === 'wait' ? 'q_no50_both' : 'q_no50_after'))}</p>{/if}
    <div class="go">
      <button class="pbtn ink" type="button" data-sgo disabled={busy || (S.k === 'transit' && !S.map)} onclick={go}>{t('st_go')}</button>
      <button class="pbtn" type="button" data-sback onclick={() => { C.step = {k:''}; }}>{t('m_trig_back')}</button>
    </div>
  {/if}
</div>

<style>
  .cz-step{position:relative;margin:12px 0 0 56px;padding:14px 16px 16px 26px;background:var(--plate);box-shadow:0 0 0 1px var(--line3),0 10px 22px var(--sh)}
  .cz-step::before{content:"";position:absolute;left:10px;top:12px;bottom:12px;width:2px;
    background:repeating-linear-gradient(180deg,var(--acc) 0 9px,transparent 9px 16px)}
  .cz-step::after{content:"";position:absolute;left:7px;top:8px;bottom:8px;width:8px;pointer-events:none;
    background:radial-gradient(circle,var(--fg3) 1.6px,transparent 2.2px) 0 0/8px 16px repeat-y;opacity:.6}
  .cap{display:flex;align-items:center;gap:7px;margin-bottom:10px;font:600 12.5px/1.3 var(--f-zh);color:var(--fg)}
  .cap::before{content:"";flex:none;width:7px;height:7px;background:var(--acc)}
  .cap.will{margin:14px 0 6px;font-size:11.5px;color:var(--fg2)}
  .kinds{display:grid;gap:5px}
  .kinds button{display:grid;grid-template-columns:auto minmax(0,1fr);align-items:baseline;gap:10px;padding:8px 10px;text-align:left;box-shadow:inset 0 0 0 1px var(--line2)}
  .kinds button:hover{box-shadow:inset 0 0 0 1px var(--acc)}
  .kinds b{font:600 12.5px/1.3 var(--f-zh);color:var(--fg)}
  .kinds span{font:11.5px/1.3 var(--f-zh);color:var(--fg3);overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
  .kinds button:hover b{color:var(--acc-hi)}
  .kinds button:disabled{opacity:.45;cursor:default;box-shadow:inset 0 0 0 1px var(--line2)}
  .kinds button:disabled b{color:var(--fg)}
  .hint.addon{margin-top:8px}
  .fld{display:grid;gap:4px;margin-bottom:9px}
  .fld i{font:600 11px/1.3 var(--f-zh);font-style:normal;color:var(--fg2)}
  .fld input,.fld select{width:100%;min-width:0;height:30px;padding:0 8px;background:var(--paper);border:1px solid var(--line2);font:12px/1 var(--f-zh);color:var(--fg);outline:none}
  .fld .mono{font:11.5px/1 var(--f-mono)}
  .fld input:focus,.fld select:focus{border-color:var(--acc)}
  .hint{margin:0;font:12px/1.6 var(--f-zh);color:var(--fg2)}
  .hint.no50{margin-top:6px;font-size:11.5px;color:var(--warn)}
  .go{display:flex;flex-wrap:wrap;gap:6px;margin-top:12px}
  .go .pbtn{height:30px;padding:0 12px;font-size:12px}
  .go .pbtn:disabled{opacity:.45;cursor:default;filter:none}
  @media (max-width:860px){.cz-step{margin-left:0}}
</style>
