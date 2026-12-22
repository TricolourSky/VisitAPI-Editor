<script module>
  let moreOpen = $state(false);
</script>

<script>
  import QuestPick from './QuestPick.svelte';
  import { dlg, roSay } from '../../lib/dialogue.svelte.js';
  import { dlgNumber } from '../../lib/dlg.js';
  import { itemsDead } from '../../lib/dlgedit.js';
  import { qref, kindOf } from '../../lib/questref.svelte.js';
  import { successSay } from '../../lib/optrules.js';
  import { isEmptyNode, hasNode } from '../../lib/trig.js';
  import { Q, touch, load as loadQuests, save as saveQuests, qt } from '../../shared/quest/index.js';
  import { mediaUrl } from '../../lib/api.js';
  import { toast } from '../../lib/shell.svelte.js';
  import { t } from '../copy.js';

  let { o } = $props();
  const SDV = [null, -0.05, -0.01, 0.01, 0.05, 0.1];
  // svelte-ignore state_referenced_locally
  let stv = $state(o.standing ? String(o.standing.d) : ''), cfk = $state(o.confirm?.key || '');
  // svelte-ignore state_referenced_locally
  let sv =$state(o.setvar ? o.setvar.n + '=' + o.setvar.v : ''), iv = $state(o.ifvar ? o.ifvar.n + '=' + o.ifvar.v : '');
  let ssPend = $state(false), cfPick = $state(false);
  loadQuests();
  const SS = [2, 4, 5];
  const count = $derived([o.standing, o.setst, o.setvar, o.ifvar, o.once, o.always, o.ifitems, o.confirm].filter(Boolean).length);
  const keep = () => o.standing?.who || null;
  const sdl = d => d == null ? t('st_none') : (d > 0 ? '+' : '−') + Math.abs(d);
  function stEnter(e){
    if (e.key !== 'Enter') return;
    const v = stv.trim();
    if (v && !dlgNumber(v)){ toast(t('tBadNum'), 'bad'); return; }
    o.standing = Number(v) ? {who:keep(), d:Number(v)} : null;
  }
  function varEnter(e, key, val){
    if (e.key !== 'Enter') return;
    const v = val.trim(), m = /^([^=\s]+)\s*=\s*([+-]?\d+)$/.exec(v);
    if (v && (!m || !Number.isSafeInteger(Number(m[2])) || Number(m[2]) < -2147483648 || Number(m[2]) > 2147483647)){ toast(t('tBadNum'), 'bad'); return; }
    o[key] = m ? {n:m[1], v:parseInt(m[2], 10)} : null;
  }
  function cfEnter(e){ if (e.key !== 'Enter') return; const k = cfk.trim().split(/\s+/)[0]; o.confirm = k ? {key:k, no:o.confirm?.no || null} : null; }
  async function cfAsk(e, L){
    if (e.key !== 'Enter' || !Q.db?.ok) return;
    /* 4.1.6 的预览只能看：这一下会当场存任务库（连预览里存不进去的抽屉改动一起写），同点台词、＋新建任务一样拦下；
       框里打的字退回去，说一声改动没留下 */
    if (dlg.conv){ e.currentTarget.value = (Q.db.locales[L] || {})[o.confirm.key] ?? ''; roSay(true); return; }
    (Q.db.locales[L] ??= {})[o.confirm.key] = e.currentTarget.value.trim(); touch();
    const why = await saveQuests(false);
    toast(why || (Q.said ? qt(Q.said) : t('saved_ok')), why ? 'bad' : 'ok');
  }
  const has = f => dlg.assets.choices.some(x => x.name.toLowerCase() === f.toLowerCase());
  const pairs = $derived([...new Set(dlg.assets.choices.map(x => x.name.match(/^(.+)_yes\.png$/i)?.[1]).filter(Boolean))].filter(k => has(k + '_no.png')));
  const ssSay = $derived(o.setst?.v === 4 ? successSay(dlg.doc, o.setst.q, kindOf) : null);
</script>

<details class="sh-more" open={moreOpen} ontoggle={e => { moreOpen = e.currentTarget.open; }}>
  <summary>{t('oc_more')}<em>{count || t('oc_more_d')}</em></summary>
  <div>
    <h4 class="sh-h4">{t('st_h')}</h4>
    <div class="sw2">{#each SDV as d}<button type="button" aria-pressed={(o.standing?.d ?? null) === d} onclick={() => { o.standing = d == null ? null : {who:keep(), d}; stv = d == null ? '' : String(d); }}>{sdl(d)}</button>{/each}</div>
    <label class="fld"><i>{t('st_val')}</i><input class="inp" bind:value={stv} onkeydown={stEnter} placeholder="+0.05" /></label>
    <p class="sh-note">{t('st_d')} {t('st_self50')}</p>

    <h4 class="sh-h4">{t('ss_h')}</h4>
    {#if o.setst}
      <QuestPick value={o.setst.q} act="setstatus" onpick={q => { o.setst.q = q; }} />
      <div class="fld"><div class="sw2">{#each SS as x}<button type="button" aria-pressed={o.setst.v === x} onclick={() => { o.setst.v = x; }}>{t('st' + x)}</button>{/each}</div></div>
      {#if !SS.includes(o.setst.v)}<p class="say bad">✖ {t('ss_bad50', t('st' + o.setst.v))}</p>{/if}
      {#if ssSay}<p class="say info">{t(ssSay)}</p>{/if}
      <div class="sh-acts"><button class="lnk del" type="button" onclick={() => { o.setst = null; }}>{t('ss_off')}</button></div>
    {:else if ssPend}<QuestPick act="setstatus" onpick={q => { o.setst = {q, v:4}; ssPend = false; }} />
    {:else}<button class="oc-add" type="button" onclick={() => { ssPend = true; }}>{t('ss_on')}</button>{/if}
    <p class="sh-note">{t('ss_d')}</p>

    <h4 class="sh-h4">{t('cf_h')}</h4>
    <label class="fld"><i>{t('cf_key')}</i><input class="inp" bind:value={cfk} onkeydown={cfEnter} placeholder="my_choice" spellcheck="false" /></label>
    {#if o.confirm}
      <label class="fld"><i>{t('cf_no')}</i><select class="inp" onchange={e => { o.confirm.no = e.currentTarget.value || null; }}>
        <option value="" selected={!o.confirm.no}>{t('cf_no_def')}</option>
        {#if o.confirm.no && !hasNode(dlg.doc, o.confirm.no)}<option value={o.confirm.no} selected>⚠ {o.confirm.no}</option>{/if}
        {#each dlg.doc.order as id (id)}<option value={id} selected={id === o.confirm.no}>{id}</option>{/each}
      </select></label>
      {#if hasNode(dlg.doc, o.confirm.no) && isEmptyNode(dlg.doc.nodes[o.confirm.no])}<p class="say bad">✖ {t('tr_r_empty', o.confirm.no)}</p>{/if}
      {#if qref.lib?.ok}
        {#each [['ch', 'cf_qzh'], ['en', 'cf_qen']] as [L, k] (L)}
          <label class="fld"><i>{t(k)}</i><input class="inp" value={(qref.lib.locales[L] || {})[o.confirm.key] ?? ''} placeholder={t('cf_qph')} spellcheck="false"
            onkeydown={e => cfAsk(e, L)} /></label>
        {/each}
      {:else}<p class="sh-note">{t('m_confirm_q_nolib')}</p>{/if}
      <div class="cfart">
        {#each ['yes', 'no'] as side}{@const f = o.confirm.key + '_' + side + '.png'}
          <figure>{#if has(f)}<img src={mediaUrl(f, 'images/choices')} alt="" />{:else}<div class="nopic">?</div>{/if}<figcaption>{t(side === 'yes' ? 'cf_yes' : 'cf_no2')} · {f}</figcaption></figure>
        {/each}
      </div>
      <div class="sh-acts"><button class="lnk" type="button" aria-expanded={cfPick} onclick={() => { cfPick = !cfPick; }}>{t('cf_pick')}</button></div>
      {#if cfPick}
        {#if pairs.length}<div class="cfpick">{#each pairs as k}<button type="button" onclick={() => { o.confirm = {key:k, no:o.confirm?.no || null}; cfk = k; cfPick = false; }}><img src={mediaUrl(k + '_yes.png', 'images/choices')} alt="" /><img src={mediaUrl(k + '_no.png', 'images/choices')} alt="" /><span>{k}</span></button>{/each}</div>
        {:else}<p class="sh-note">{t('m_cf_none')}</p>{/if}
      {/if}
    {/if}
    <p class="sh-note">{t('cf_d')}</p>

    <h4 class="sh-h4">{t('var_h')}</h4>
    <label class="fld"><i>{t('var_set')}</i><input class="inp" bind:value={sv} onkeydown={e => varEnter(e, 'setvar', sv)} placeholder="route=1" spellcheck="false" /></label>
    <label class="fld"><i>{t('var_if')}</i><input class="inp" bind:value={iv} onkeydown={e => varEnter(e, 'ifvar', iv)} placeholder="route=1" spellcheck="false" /></label>
    <p class="sh-note">{t('var_d')}</p>

    <h4 class="sh-h4">{t('oth_h')}</h4>
    <div class="sw2">
      <button type="button" aria-pressed={!!o.once} onclick={() => { o.once = !o.once; }}>{t('c_once')}</button>
      <button type="button" aria-pressed={!!o.always} onclick={() => { o.always = !o.always; }}>always</button>
      <button type="button" aria-pressed={!!o.ifitems} onclick={() => { o.ifitems = o.ifitems ? null : {q:''}; }}>{t('items')}</button>
    </div>
    {#if itemsDead(o)}<p class="say bad">✖ {t('items_dead')}</p>{/if}
    <p class="sh-note">{t('items_d')}</p>
  </div>
</details>

<style>
  .cfart{display:grid;grid-template-columns:1fr 1fr;gap:8px;margin-top:10px}
  .cfart figure{margin:0;min-width:0}
  .cfart img{display:block;width:100%;aspect-ratio:700/410;object-fit:cover;background:var(--ink2)}
  .nopic{aspect-ratio:700/410;display:grid;place-items:center;background:var(--ink2);box-shadow:inset 0 0 0 1px var(--line2);color:var(--fg3);font:700 18px/1 var(--f-mono)}
  .cfart figcaption{margin-top:5px;font:500 10px/1.3 var(--f-mono);color:var(--fg3);overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
  .cfpick{display:grid;grid-template-columns:1fr 1fr;gap:6px;margin-top:8px}
  .cfpick button{display:grid;grid-template-columns:1fr 1fr;gap:3px;padding:4px;background:var(--paper);box-shadow:0 0 0 1px var(--line2);text-align:left}
  .cfpick button:hover{box-shadow:0 0 0 1px var(--acc)}
  .cfpick img{width:100%;aspect-ratio:700/410;object-fit:cover}
  .cfpick span{grid-column:1/-1;font:500 10.5px/1.2 var(--f-mono);color:var(--fg2);overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
</style>
