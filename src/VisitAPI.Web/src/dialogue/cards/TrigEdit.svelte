<script>
  import QuestPick from './QuestPick.svelte';
  import { dlg } from '../../lib/dialogue.svelte.js';
  import { dlgNumber } from '../../lib/dlg.js';
  import { dropHead, docLangs } from '../../lib/dlgedit.js';
  import { place } from '../../lib/route.js';
  import { qget, qlabel as qn, gateDead, kindOf, loadKinds, chapters } from '../../lib/questref.svelte.js';
  import { Q } from '../../shared/quest/index.js';
  import { areaName, condLabel } from '../../shared/quest/text.js';
  import { MAPS, AREAS, S3, WIDE, ACTS, actOf, questOf, isBox, isVisit, isArea, hasXy, hidFill, isCoord, num, howOf, setHow, fixHow, setAct,
    pickVisit, settlePv, aliasOf, aliasKeep, tailComment, trigText, gateQ, gateS, gateX, gateOf, pasteF11, finishKind, trigRules, trigSay, radiusOf, distOf,
    hasNode } from '../../lib/trig.js';
  import { confirmBox } from '../../lib/shell.svelte.js';
  import { t } from '../copy.js';

  let { i, back } = $props();
  loadKinds();
  const doc = $derived(dlg.doc), tr = $derived(doc.triggers[i]);
  const raid = $derived(tr.kind === 'raid'), act = $derived(actOf(tr)), q = $derived(questOf(tr)), kind = $derived(kindOf(q));
  const box = $derived(isBox(tr, kind)), how = $derived(howOf(tr, box)), fk = $derived(act === 'finish' ? finishKind(tr, kind) : '');
  const area = a => { const k = AREAS.findIndex(x => x.toLowerCase() === String(a).toLowerCase()); return k >= 0 && Q.db?.areas?.some(x => x.type === k) ? areaName(k) : place(a); };
  const byArea = $derived(!raid && isArea(tr.place));
  const maps = $derived(raid ? tr.place.split(',').filter(Boolean) : []);
  const chapList = $derived(chapters());
  const objName = (qid, cid) => condLabel(qget(qid), cid);
  const visitCond = $derived(kind?.visit?.find(v => v[1] === tr.zone)?.[0] || '');
  const gq = $derived(gateQ(tr)), gs = $derived(gateS(tr)), gx = $derived(gateX(tr)), dead = $derived(gq && gs.length && !gx.length ? gateDead(gq, gs) : '');
  const objs = $derived((qget(gq)?.conditions?.AvailableForFinish || []).filter(c => c.id).map(c => ({id:c.id, label:objName(gq, c.id)})));
  const text = $derived(trigText(tr, aliasKeep(aliasOf(doc), tr.raw))), same = $derived(!!tr.raw && text === tr.c0);
  const xyz = $derived(hasXy(tr));
  const coord = $derived(how === 'enter' ? t('tr_xy_any') : byArea ? t('tr_xy_area', area(tr.place)) : !xyz ? t('tr_xy_none')
    : t(how === 'wide' ? 'tr_xy_wide' : 'tr_xy', tr.x, tr.y, tr.z, radiusOf(tr)));
  const hid = $derived(!raid && !box ? '_h' : '');
  const hd = $derived(hid && !byArea && how !== 'enter' ? '_hx' : hid);
  const howNote = $derived(t('tr_hd_' + how + hd, distOf(tr, how, act), tr.prompt || t('tr_prompt_def'), num(tr.enter) || 'N', t('tr_a_' + (act || 'node')), area(tr.place), WIDE)
    + (how === 'walk' && tr.enter ? t('tr_hd_late', num(tr.enter)) : ''));
  const rules = $derived(trigRules(tr, {doc, kind, qn, done:Q.db?.ok ? objs.map(o => o.id) : undefined}));
  const say = $derived(trigSay(tr, {T:t, qn, pl:place, area, kind, obj:objName(q, visitCond), done:tr.done ? objName(gq, tr.done) : ''}));
  const showXy = $derived(raid || !byArea || !xyz), showSec = $derived(how === 'enter' || how === 'wide' || (how === 'walk' && tr.enter !== ''));
  const showZone = $derived(act !== 'node' || !!tr.zone), showPrompt = $derived(how === 'look' || !!tr.prompt);
  const zoneNote = $derived(act === 'node' ? 'tr_zone_d' : box ? (raid ? 'tr_zone_d_box' : 'tr_zone_d_hidbox') : 'tr_zone_d_act');
  const vis = $derived({x:showXy, y:showXy, z:showXy, dist:showXy, enter:showSec, zone:showZone, prompt:showPrompt});

  let bad = $state({});
  const isBad = k => !!bad[k] && bad[k].at === tr[k] && vis[k];
  const pos = v => dlgNumber(v) && +v >= 0 && !v.startsWith('-');
  const OK = {dist:pos, enter:pos, zone:v => /^[^\s"#]+$/.test(v), prompt:v => !/["\r\n]/.test(v)};
  function type(k, v){
    v = v.trim();
    if (v === '' ? k === 'enter' && how !== 'walk' : !OK[k](v)){ bad[k] = {at:tr[k]}; return; }
    bad[k] = null;
    if (k === 'dist' && tr._xy) delete tr._xy.dist;
    if (k === 'prompt') keepTr(v);
    tr[k] = v;
  }
  function typeXy(row){
    const v = [...row.querySelectorAll('input')].map(x => x.value.trim()), K = ['x', 'y', 'z'];
    if (v.every(s => s === '')){ K.forEach(k => { bad[k] = null; tr[k] = null; }); if (tr._xy) tr._xy.xy = false; return; }
    K.forEach((k, j) => { bad[k] = isCoord(v[j]) ? null : {at:tr[k]}; });
    if (v.every(isCoord)){ K.forEach((k, j) => { tr[k] = v[j]; }); if (tr._xy) tr._xy.xy = false; }
  }
  let trAside = null;
  function keepTr(v){
    if (!v && tr.prompt && doc.trigTr?.[i]){ trAside = doc.trigTr[i]; doc.trigTr[i] = null; }
    else if (v && !tr.prompt && trAside){ (doc.trigTr ??= [])[i] = trAside; trAside = null; }
  }
  function togMap(m){
    const on = new Set(maps); if (on.has(m)) on.delete(m); else on.add(m);
    tr.place = [...MAPS, ...maps.filter(x => !MAPS.includes(x))].filter(x => on.has(x)).join(',');
  }
  function setKind(k){
    if (k === tr.kind) return;
    if (k === 'hideout'){ tr._maps = tr.place; tr.place = 'IntelligenceCenter'; }
    else { tr.place = tr._maps || S3.join(','); delete tr._maps; }
    tr.kind = k; hidFill(tr);
  }
  function pickAct(a){
    if (a === act) return;
    const chap = !!q && (chapList.includes(q) || !!kind?.chapter), was = tr._pv?.box ?? box;
    setAct(tr, a, dlg.cur, chap ? q : chapList[0] || '', !chap);
    delete tr._pv;
    if (a === 'finish') visitNow(kindOf(tr.finish), {was:null, box:was});
    if (a !== 'finish' || kindOf(tr.finish) !== undefined) fixHow(tr, isBox(tr, kindOf(tr.finish)), was);
  }
  function visitNow(k, pv){ if (k === undefined) tr._pv = pv; else { delete tr._pv; pickVisit(tr, k, pv.was); } }
  function pickQ(v){
    const pv = tr._pv, from = act === 'finish' ? tr.finish : '', fk = from ? kindOf(from) : undefined;
    const was = fk !== undefined ? fk : pv ? pv.was : undefined, origin = fk !== undefined ? from : pv?.from ?? from, wasBox = pv?.box ?? box;
    tr[act] = v;
    if (act !== 'finish') return;
    visitNow(kindOf(v), {was, from:origin, box:wasBox});
    if (kindOf(v) !== undefined) fixHow(tr, isBox(tr, kindOf(v)), wasBox);
  }
  $effect(() => { settlePv(tr, kind, kindOf); });
  const pickObj = z => { const was = box; delete tr._pv; tr.zone = z; fixHow(tr, isBox(tr, kind), was); };
  const setGate = (v, s) => { if (v !== gq) tr.done = ''; tr.gate = gateOf(v, s, v === gq ? gx : []); };
  function gsToggle(x){ const s = [...gs], at = s.indexOf(x); if (at < 0) s.push(x); else if (s.length + gx.length > 1) s.splice(at, 1); setGate(gq, s); }
  function trSet(l, v){
    doc.trigTr ??= []; const bag = doc.trigTr[i] || (doc.trigTr[i] = {});
    if (v.trim()) bag[l] = v.trim(); else { delete bag[l]; if (!Object.keys(bag).length) doc.trigTr[i] = null; }
  }
  async function del(){ if (!await confirmBox(t('m_trig_delask'))) return; const d = doc, k = i; back(); dropHead(d, 'trigger', k); }
</script>

<pre class="raw">{same ? tr.raw : text + tailComment(tr.raw)}</pre>
<p class="sh-note st">{t(same ? 'tr_raw_same' : tr.raw ? 'tr_raw_edit' : 'tr_raw_new')}</p>

<h4 class="sh-h4">{t('tr_where')}</h4>
<label class="fld"><i>{t('tr_paste')}</i><input class="inp" oninput={e => pasteF11(tr, e.currentTarget.value)} placeholder="[coord] (213.88, -37.21, -270.83)  location=Shoreline" spellcheck="false" /></label>
{#if raid}
  <div class="fld"><i>{t('tr_maps')}</i><div class="sw2">{#each [...MAPS, ...maps.filter(m => !MAPS.includes(m))] as m}<button type="button" aria-pressed={maps.includes(m)} onclick={() => togMap(m)}>{place(m)}</button>{/each}</div></div>
  <p class="sh-note">{t('tr_maps_d')}</p>
{:else}
  <label class="fld"><i>{t('tr_area')}</i><select class="inp" onchange={e => { tr.place = e.currentTarget.value; hidFill(tr); }}>
    {#if !byArea}<option value={tr.place} selected>{t('tr_area_x', tr.place)}</option>{/if}
    {#each AREAS as a}<option value={a} selected={a.toLowerCase() === tr.place.toLowerCase()}>{area(a)}</option>{/each}
  </select></label>
  <p class="sh-note">{t('tr_area_d')}</p>
{/if}
<p class="sh-note mono">{coord}</p>

<h4 class="sh-h4">{t('tr_how')}</h4>
{#each box ? ['walk', 'wide'] : ['look', 'auto', 'enter'] as h}<button class="how" type="button" aria-pressed={how === h} onclick={() => setHow(tr, h)}>{t('tr_h_' + h + hid)}</button>{/each}
<p class="sh-note">{howNote}</p>
{#if showSec}<label class="fld"><i>{t(raid ? 'tr_sec' : 'tr_sec_h')}</i><input class="inp" class:bad={isBad('enter')} value={tr.enter} oninput={e => type('enter', e.currentTarget.value)} placeholder="15" /></label>{/if}

<h4 class="sh-h4">{t('tr_then')}</h4>
<div class="sw2">{#each ACTS as a}<button type="button" aria-pressed={act === a} disabled={a === 'start' && !raid} onclick={() => pickAct(a)}>{t('tr_a_' + a)}</button>{/each}</div>
{#if act === 'node'}
  <label class="fld"><i>{t('tr_node')}</i><select class="inp" onchange={e => { tr.node = e.currentTarget.value; }}>
    <option value="@start" selected={tr.node === '@start'}>{t('tr_entry')}</option>
    {#if tr.node !== '@start' && !hasNode(doc, tr.node)}<option value={tr.node} selected>⚠ {tr.node}</option>{/if}
    {#each doc.order as id (id)}<option value={id} selected={id === tr.node}>{id}</option>{/each}
  </select></label>
{:else if act === 'start'}
  <label class="fld"><i>{t('tr_chap')}</i><select class="inp" onchange={e => { tr.start = e.currentTarget.value; }}>
    {#if !chapList.includes(tr.start)}<option value={tr.start} selected>{tr.start ? qn(tr.start) : t('tr_chap_none')}</option>{/if}
    {#each chapList as id (id)}<option value={id} selected={id === tr.start}>{qn(id)}</option>{/each}
  </select></label>
  <p class="sh-note">{t('tr_chap_d')}</p>
{:else if act}
  <div class="fld"><i>{t('tr_quest')}</i><QuestPick value={q} onpick={pickQ} /></div>
  {#if act === 'finish' && kind?.visit?.length}
    <label class="fld"><i>{t('tr_fin_how')}</i><select class="inp" onchange={e => pickObj(e.currentTarget.value)}>
      <option value="" selected={!isVisit(tr, kind)}>{t('tr_fin_direct')}</option>
      {#each kind.visit as v (v[0] + v[1])}<option value={v[1]} selected={isVisit(tr, kind) && tr.zone === v[1]}>{t('tr_fin_visit', objName(q, v[0]))}</option>{/each}
    </select></label>
  {/if}
  {#if tr._pv}<p class="say warn">⚠ {t('tr_pv_wait', qn(q))}</p>{/if}
  {#if fk === 'real' || fk === 'unknown'}<p class="say warn">⚠ {t('tr_fk_' + fk, qn(q))}</p>
  {:else if fk && fk !== 'chapter'}<p class="sh-note">{t('tr_fk_' + fk, fk === 'visit' ? objName(q, visitCond) : qn(q), qn(q), tr.zone)}</p>
  {:else if act === 'accept' && kind && !kind.chapter && !kind.chapterTask}<p class="sh-note">{t('tr_acc_ok')}</p>{/if}
{/if}
{#if showPrompt}
  <label class="fld"><i>{t('tr_prompt')}</i><input class="inp" class:bad={isBad('prompt')} value={tr.prompt} oninput={e => type('prompt', e.currentTarget.value)} placeholder={t('tr_prompt_ph')} /></label>
  {#if tr.prompt}{#each docLangs(doc, dlg.added) as l}<label class="fld"><i>{t('tr_prompt')} · {l.toUpperCase()}</i><input class="inp" value={doc.trigTr?.[i]?.[l] ?? ''} oninput={e => trSet(l, e.currentTarget.value)} placeholder={tr.prompt} /></label>{/each}{/if}
  {#if how !== 'look'}<p class="sh-note">{t('tr_prompt_unused')}</p>
  {:else if act !== 'node' && !tr.prompt}<p class="sh-note">{t('tr_prompt_note')}</p>{/if}
{/if}

<h4 class="sh-h4">{t('tr_valid')}</h4>
<QuestPick value={gq} none={t('tr_gate_no')} onpick={v => setGate(v, gs.length || gx.length ? gs : [2])} />
{#if gq}
  <div class="sw2" style="margin-top:8px">{#each [0, 1, 2, 3, 4, 5] as x}<button type="button" aria-pressed={gs.includes(x)} onclick={() => gsToggle(x)}>{t('st' + x)}</button>{/each}</div>
  {#if gx.length}<p class="sh-note">{t('tr_gate_x', gx.join(' / '))}</p>{/if}
  <label class="fld"><i>{t('tr_done')}</i><select class="inp" onchange={e => { tr.done = e.currentTarget.value; }}>
    <option value="" selected={!tr.done}>{t('tr_done_no')}</option>
    {#if tr.done && !objs.some(o => o.id === tr.done)}<option value={tr.done} selected>{t('tr_done_x', tr.done.slice(0, 8))}</option>{/if}
    {#each objs as o (o.id)}<option value={o.id} selected={o.id === tr.done}>{o.label}</option>{/each}
  </select></label>
  <p class="sh-note">{t('tr_done_d')}</p>
{/if}
{#if dead}<p class="say bad">✖ {t(dead, qn(gq))}</p>{/if}
{#each rules as r}<p class="say {r[0]}">{r[0] === 'bad' ? '✖' : '⚠'} {t(r[1], ...r.slice(2))}</p>{/each}
<p class="say">✔ {say}</p>

<details class="sh-more"><summary>{t('tr_more')}<em>{t('tr_more_d')}</em></summary>
  <div>
    <h4 class="sh-h4">{t('tr_kind')}</h4>
    <div class="sw2">{#each ['raid', 'hideout'] as k}<button type="button" aria-pressed={tr.kind === k} onclick={() => setKind(k)}>{t('tr_k_' + k)}</button>{/each}</div>
    {#if showXy}
      <div class="fld"><i>{t('tr_xyz')}</i><div class="xyz">{#each ['x', 'y', 'z'] as k}<input class="inp" class:bad={isBad(k)} value={tr[k] ?? ''} oninput={e => typeXy(e.currentTarget.parentElement)} placeholder="0" spellcheck="false" />{/each}</div></div>
      <label class="fld"><i>{t('tr_dist')}</i><input class="inp" class:bad={isBad('dist')} value={tr.dist} oninput={e => type('dist', e.currentTarget.value)} placeholder="0.5" /></label>
    {/if}
    {#if act === 'node' || tr.once}
      <div class="sw2" style="margin-top:10px"><button type="button" aria-pressed={!!tr.once} onclick={() => { tr.once = !tr.once; }}>{t('tr_once')}</button></div>
      <p class="sh-note">{t('tr_once_d')}</p>
    {/if}
    {#if showZone}
      <label class="fld"><i>{t('tr_zone')}</i><input class="inp" class:bad={isBad('zone')} value={tr.zone} oninput={e => type('zone', e.currentTarget.value)} placeholder={t('tr_zone_ph')} spellcheck="false" /></label>
      <p class="sh-note">{t(zoneNote)}</p>
    {/if}
  </div>
</details>
{#if Object.keys(bad).some(isBad)}<p class="say bad">✖ {t('invalid_trigger')}</p>{/if}
<div class="sh-acts"><button class="lnk" type="button" onclick={back}>{t('tr_back')}</button><button class="lnk del" type="button" onclick={del}>{t('tr_del')}</button></div>

<style>
  .raw{margin:2px 0 0;padding:8px 10px;background:var(--ink2);box-shadow:inset 0 0 0 1px var(--line2);font:500 11px/1.6 var(--f-mono);color:var(--fg2);white-space:pre-wrap;word-break:break-all}
  .st{margin-top:4px}
  .mono{font-family:var(--f-mono)}
  .sw2 button:disabled{opacity:.35;cursor:default}
</style>
