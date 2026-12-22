<script>
  import QuestPick from './QuestPick.svelte';
  import OptWhen from './OptWhen.svelte';
  import OptMore from './OptMore.svelte';
  import { dlg, select, openFile, extEnsure, extBad } from '../../lib/dialogue.svelte.js';
  import { qids, RESERVED } from '../../lib/dlg.js';
  import { isExt, setTr, targetLabel } from '../../lib/dlgedit.js';
  import { qname, qlabel, kindOf, loadKinds } from '../../lib/questref.svelte.js';
  import { optRules } from '../../lib/optrules.js';
  import { isEmptyNode, hasNode } from '../../lib/trig.js';
  import { t } from '../copy.js';

  let { o, i } = $props();
  loadKinds();
  const rules = $derived(optRules(dlg.doc, o, {kindOf, qn:qlabel, T:t}));
  const KINDS = ['accept', 'complete', 'handover'];
  // svelte-ignore state_referenced_locally
  let pend = $state(null), ext = $state(isExt(o.to) ? o.to : '');
  const al = $derived(o.act ? qids(o.act.q) : []);
  const text = $derived(dlg.tl ? (o.tr?.[dlg.tl] ?? '') : o.t);
  const setText = v => { if (dlg.tl) setTr(o, 'tr', dlg.tl, v); else o.t = v; };
  function kind(k){
    pend = null;
    if (!k){ o.act = null; return; }
    if (o.act){ if (k === 'handover' && al.length > 1) o.act.q = al[0]; o.act.kind = k; return; }
    pend = k;
  }
  const pickAct = (j, q) => { const l = [...al]; l[j] = q; o.act.q = l.filter(Boolean).join(' '); };
  function swap(j){ const a = o.extraActs[j]; if (o.act) o.extraActs[j] = o.act; else o.extraActs.splice(j, 1); o.act = a; }
  const setTo = v => { o.to = v || null; };
  function del(){ dlg.doc.nodes[dlg.cur].opts.splice(i, 1); dlg.sheet = null; }
</script>

{#if dlg.tl}<p class="ta-orig"><i>{t('lt_orig')}</i>{o.t}</p>{/if}
<textarea class="ta" rows="1" spellcheck="false" aria-label="OPTION {i + 1}" placeholder={dlg.tl ? o.t : t('phOpt')} value={text} oninput={e => setText(e.currentTarget.value)}></textarea>

<h4 class="sh-h4">{t('oc_what')}</h4>
<div class="sw2">
  {#each ['', ...KINDS] as k}<button type="button" aria-pressed={(pend ?? o.act?.kind ?? '') === k} onclick={() => kind(k)}>{t(k ? 'a_' + k : 'a_talk')}</button>{/each}
</div>
{#if pend}
  <div class="qrow"><QuestPick act={pend} onpick={q => { o.act = {kind:pend, q}; pend = null; }} /></div>
{:else if o.act}
  {#each al.length ? al : [''] as q, j (j)}
    <div class="qrow"><QuestPick value={q} act={o.act.kind} onpick={v => pickAct(j, v)} /></div>
  {/each}
{/if}
{#each o.extraActs || [] as a, j}
  <button class="trow" type="button" onclick={() => swap(j)}><span><b>{t('a_' + a.kind)} · {qids(a.q).map(q => qname(q) || q).join('、')}</b><small>{t('oc_swap')}</small></span></button>
{/each}
{#each rules as [lv, k, ...a]}<p class="say {lv}">{lv === 'bad' ? '✖' : '⚠'} {t(k, ...a)}</p>{/each}

<OptWhen {o} />

<h4 class="sh-h4">{t('oc_to')}</h4>
<div class="qrow">
  <select class="inp" onchange={e => setTo(e.currentTarget.value)} aria-label={t('oc_to')}>
    {#if o.to && !hasNode(dlg.doc, o.to) && !RESERVED.includes(o.to)}<option value={o.to} selected>{targetLabel(o.to, t, ' · ' + t('to_bad'))}</option>{/if}
    <option value="" selected={!o.to}>{t('oc_endOpt')}</option>
    <optgroup label={t('to_nodes')}>{#each dlg.doc.order as id (id)}<option value={id} selected={o.to === id}>{id}</option>{/each}</optgroup>
    <optgroup label={t('to_rsv')}>{#each RESERVED as r}<option value={r} selected={o.to === r}>{r} · {t('rsv_' + r.slice(1))}</option>{/each}</optgroup>
  </select>
  {#if hasNode(dlg.doc, o.to)}<button class="go" type="button" onclick={() => select(o.to)}>{t('oc_go')} <svg viewBox="0 0 24 12" aria-hidden="true"><path d="M1 6h21M17 1l5 5-5 5"/></svg></button>{/if}
</div>
{#if hasNode(dlg.doc, o.to) && isEmptyNode(dlg.doc.nodes[o.to])}<p class="say bad">✖ {t('tr_r_empty', o.to)}</p>{/if}
<label class="fld"><i>{t('to_ext')}</i><input class="inp" class:bad={ext.trim() && !isExt(ext.trim())} bind:value={ext} placeholder={t('to_ext_ph')} spellcheck="false"
  onkeydown={e => { if (e.key === 'Enter' && isExt(ext.trim())){ o.to = ext.trim(); extEnsure(); } }} /></label>
{#if isExt(o.to)}
  <div class="sh-acts"><button class="lnk" type="button" onclick={() => openFile(o.to.slice(0, 24) + '.dlg', o.to.slice(25))}>{t('to_ext_open')}</button></div>
  {#if extBad(o.to)}<p class="say bad">✖ {extBad(o.to)}</p>{/if}
{/if}
<p class="sh-note">{t('to_ext_d')}</p>

<OptMore {o} />
<button class="sh-del" type="button" onclick={del}>{t('m_del')}</button>
