<script>
  import TrigEdit from './TrigEdit.svelte';
  import { dlg } from '../../lib/dialogue.svelte.js';
  import { addTrigger } from '../../lib/dlgedit.js';
  import { place } from '../../lib/route.js';
  import { qlabel as qn, kindOf, loadKinds } from '../../lib/questref.svelte.js';
  import { actOf, questOf, opensNode, isBox, howShort, gateQ, gateS, gateX } from '../../lib/trig.js';
  import { pad2 } from '../../lib/pages.js';
  import { t } from '../copy.js';

  let { i } = $props();
  loadKinds();
  const open = k => { dlg.sheet = {kind:'trig', i:k}; };
  const gate = tr => tr.gate ? t('e_if', qn(gateQ(tr)), gateS(tr).map(k => t('st' + k)).concat(gateX(tr)).join('/')) : t('tr_gate_no');
  function goes(tr){
    const a = actOf(tr);
    if (a === 'node') return tr.node === '@start' ? t('tr_act_entry') : `<${tr.node}>`;
    return a ? t('tr_act_' + a, qn(questOf(tr))) : t('tr_act_zone', tr.zone);
  }
  const how = tr => howShort(tr, isBox(tr, kindOf(tr.finish)), t);
</script>

{#if i >= 0 && dlg.doc.triggers[i] != null}
  <TrigEdit {i} back={() => open(-1)} />
{:else}
  {#each dlg.doc.triggers as tr, k}
    <button class="trow" class:cur={actOf(tr) === 'node' && opensNode(dlg.doc, tr) === dlg.cur} type="button" onclick={() => open(k)}>
      <span><b>{t('tr_k_' + tr.kind)} · {place(tr.place)} → {goes(tr)}</b><small>{how(tr)} · {gate(tr)}</small></span>
      <span class="n">{pad2(k + 1)}</span></button>
  {:else}<p class="sh-note">{t('trigNone')}</p>{/each}
  <button class="oc-add" type="button" onclick={() => open(addTrigger(dlg.doc, dlg.cur))}>{t('trigNew', dlg.cur)}</button>
  <p class="sh-note">{t('trigD')}</p>
{/if}
