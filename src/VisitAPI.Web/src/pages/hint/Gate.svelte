<script>
  import QuestSel from './QuestSel.svelte';
  import States from './States.svelte';
  import { ui } from '../../lib/prefs.svelte.js';
  import { t } from './copy.js';

  let { h } = $props();
  function pick(v){
    h.gate = v;
    if (!v) h.gateStatus = []; else if (!h.gateStatus.length) h.gateStatus = ['Started'];
  }
</script>

<h4 class="hn-h"><i>2</i>{t('hnGate')}{#if ui.lang === 'zh'}<small>ONLY IF</small>{/if}</h4>
<div class="hn-f top"><i>{t('hnQuest')}</i><div><QuestSel word={h.gate || ''} none={t('hnGateNo')} {pick} name="gate" /></div></div>
{#if h.gate}
  <div class="hn-f top"><i>{t('hnStatus')}</i><States list={h.gateStatus} set={v => { h.gateStatus = v; }} keep1 name="gstatus" /></div>
{/if}
