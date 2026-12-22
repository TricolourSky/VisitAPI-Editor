<script>
  import QuestPick from './QuestPick.svelte';
  import { dlg } from '../../lib/dialogue.svelte.js';
  import { gateDead, qlabel as qn, kindOf, qget, doneOwner, doneLabel } from '../../lib/questref.svelte.js';
  import { autoGates } from '../../lib/optrules.js';
  import { condLabel } from '../../shared/quest/text.js';
  import { t } from '../copy.js';

  let { o } = $props();
  const WHEN = [['always', null], ['active', [2, 3]], ['avail', [1]], ['done', [4]]];
  const auto = $derived(o.gate ? [] : autoGates(dlg.doc, o, kindOf) || []);
  let custom = $state(false), pend = $state(null);
  const idx = $derived.by(() => {
    if (!o.gate) return 0;
    if (custom || o.gate2 || o.gate.kind !== 'if') return 4;
    const k = WHEN.findIndex(w => w[1] && w[1].join() === (o.gate.s || []).join());
    return k < 0 ? 4 : k;
  });
  const shown = $derived(Array.isArray(pend) ? WHEN.findIndex(w => w[1] === pend) : idx);
  const dead = $derived(o.gate?.kind === 'if' && !o.gate2 ? gateDead(o.gate.q, o.gate.s) : '');
  function preset(j){
    const s = WHEN[j][1]; custom = false; pend = null;
    if (!s){ o.gate = o.gate2 = null; return; }
    if (o.gate){ o.gate.kind = 'if'; o.gate.s = [...s]; return; }
    pend = s;
  }
  function gk(k){
    pend = null;
    if (!k){ o.gate = o.gate2 || null; o.gate2 = null; return; }
    if (o.gate){ if (o.gate2?.kind === k) o.gate2.kind = o.gate.kind; o.gate.kind = k; return; }
    pend = k;
  }
  function toggle(g, x){ const s = new Set(g.s || []); if (s.has(x)){ if (s.size > 1) s.delete(x); } else s.add(x); g.s = [...s].sort((a, b) => a - b); }
  function picked(q){
    if (Array.isArray(pend)) o.gate = {kind:'if', q, s:[...pend]};
    else if (pend === 'g2') o.gate2 = {kind:o.gate.kind === 'if' ? 'ifnot' : 'if', q, s:[4]};
    else o.gate = {kind:pend, q, s:[4]};
    pend = null;
  }

  const same = (a, b) => String(a || '').toLowerCase() === String(b || '').toLowerCase();
  let dnq = $state(null);
  const owner = $derived(o.done ? doneOwner(o.done) : undefined);
  const dq = $derived(dnq || owner || '');
  const dobjs = $derived((qget(dq)?.conditions?.AvailableForFinish || []).filter(c => c.id).map(c => ({id:c.id, label:condLabel(qget(dq), c.id)})));
  const dlabel = $derived(owner ? doneLabel(o.done) : '');
  const stays = $derived.by(() => {
    if (!o.done || !owner || [o.gate, o.gate2].some(g => g?.q && same(g.q, owner))) return false;
    const a = autoGates(dlg.doc, o, kindOf);
    return a !== null && !a.some(([q]) => same(q, owner));
  });
  function dnPick(q){ if (same(q, dq)) return; dnq = q; o.done = null; }
  function dnFix(){ const g = {kind:'if', q:owner, s:[2, 3]}; if (!o.gate) o.gate = g; else if (!o.gate2) o.gate2 = g; }
</script>

{#snippet states(g)}<div class="sw2">{#each [0, 1, 2, 3, 4, 5] as x}<button type="button" aria-pressed={g.s.includes(x)} onclick={() => toggle(g, x)}>{t('st' + x)}</button>{/each}</div>{/snippet}

<h4 class="sh-h4">{t('oc_when')}</h4>
{#each WHEN as [k], j}<button class="how" type="button" aria-pressed={shown === j} onclick={() => preset(j)}>{t('wS_' + k)}</button>{/each}
{#if Array.isArray(pend)}<label class="fld"><i>{t('oc_whenQ')}</i><QuestPick act="gate" onpick={picked} /></label>
{:else if o.gate}<label class="fld"><i>{t('oc_whenQ')}</i><QuestPick value={o.gate.q} act="gate" onpick={q => { o.gate.q = q; }} /></label>{/if}
{#if dead}<p class="say bad">✖ {t(dead, qn(o.gate.q))}<button type="button" onclick={() => { o.gate.s = [2, 3]; custom = false; }}>{t('w_fix')}</button></p>
{:else if idx > 0 && idx < 4}<p class="say">✔ {t('x_' + WHEN[idx][0], qn(o.gate.q))}</p>
{:else if !o.gate && o.always}<p class="say">✔ {t('x_always')}</p>
{:else}{#each auto as [q, s, k]}<p class="say info">{t('auto_say', t('a_' + k), qn(q), s.map(x => t('st' + x)).join(' / '))}</p>{/each}{/if}

<details class="sh-more" open={idx === 4} ontoggle={e => { custom = e.currentTarget.open; }}>
  <summary>{t('w_custom')}</summary>
  <div>
    <div class="sw2" style="margin-top:10px">
      {#each [['', 'g_none'], ['if', 'g_if'], ['ifnot', 'g_ifnot']] as [k, l]}<button type="button" aria-pressed={(o.gate?.kind ?? '') === k} onclick={() => gk(k)}>{t(l)}</button>{/each}
    </div>
    {#if pend === 'if' || pend === 'ifnot' || pend === 'g2'}<div class="qrow"><QuestPick act="gate" onpick={picked} /></div>{/if}
    {#if o.gate}<div class="fld"><i>{t('g_states')}</i>{@render states(o.gate)}</div>{/if}
    {#if o.gate2}
      <h4 class="sh-h4">{t('g_' + o.gate2.kind)}</h4>
      <QuestPick value={o.gate2.q} act="gate" onpick={q => { o.gate2.q = q; }} />
      <div class="fld">{@render states(o.gate2)}</div>
      <div class="sh-acts"><button class="lnk del" type="button" onclick={() => { o.gate2 = null; }}>{t('g_del')}</button></div>
    {/if}
    {#if o.gate && !o.gate2 && pend !== 'g2'}<button class="oc-add" type="button" onclick={() => { pend = 'g2'; }}>{t('g_add')}</button>{/if}
    {#if o.gate}<p class="sh-note">{t('g_two')}</p>{/if}
  </div>
</details>

<h4 class="sh-h4">{t('dn_h')}</h4>
{#if o.done || dnq != null}
  <label class="fld"><i>{t('oc_whenQ')}</i><QuestPick value={dq} act="gate" onpick={dnPick} /></label>
  {#if dq}<label class="fld"><i>{t('dn_obj')}</i><select class="inp" onchange={e => { o.done = e.currentTarget.value || null; }}>
    <option value="" selected={!o.done}>{t('dn_pick')}</option>
    {#each dobjs as x (x.id)}<option value={x.id} selected={same(x.id, o.done)}>{x.label}</option>{/each}
  </select></label>{/if}
  {#if o.done && owner === ''}<p class="say bad">✖ {t('dn_gone', String(o.done).slice(0, 8))}</p>
  {:else if o.done && owner}<p class="say">✔ {t('dn_say', dlabel, qn(owner))}</p>
    {#if stays}<p class="say info">{t('dn_stays', qn(owner))}{#if !o.gate || !o.gate2}<button type="button" onclick={dnFix}>{t('dn_fix')}</button>{/if}</p>{/if}
  {:else if o.done}<p class="say info">{o.done}</p>{/if}
  <div class="sh-acts"><button class="lnk del" type="button" onclick={() => { o.done = null; dnq = null; }}>{t('dn_off')}</button></div>
{:else}<button class="oc-add" type="button" onclick={() => { dnq = ''; }}>{t('dn_on')}</button>{/if}
<p class="sh-note">{t('dn_d')}</p>
