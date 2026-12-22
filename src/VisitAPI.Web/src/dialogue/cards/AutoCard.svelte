<script>
  import { dlg, extBad } from '../../lib/dialogue.svelte.js';
  import { isReserved } from '../../lib/dlg.js';
  import { isExt, jumpHow, targetLabel } from '../../lib/dlgedit.js';
  import { isEmptyNode, hasNode } from '../../lib/trig.js';
  import { t } from '../copy.js';

  let { n } = $props();
  const other = $derived(n.jump && !hasNode(dlg.doc, n.jump));
  const bad = $derived(other && !isReserved(n.jump) && (!isExt(n.jump) || extBad(n.jump)));
  const how = $derived(jumpHow(n));
  const screen = $derived(['@trade', '@quests', '@tasks', '@services'].includes(n.jump));
</script>

<p class="sh-note" style="margin-top:2px">{t('autoD')}</p>
<label class="fld"><i>{t('autoTo')}</i>
  <select class="inp" onchange={e => { n.jump = e.currentTarget.value || null; }}>
    {#if other}<option value={n.jump} selected>{targetLabel(n.jump, t)}</option>{/if}
    <option value="" selected={!n.jump}>{t('autoNone')}</option>
    {#each dlg.doc.order.filter(id => id !== dlg.cur) as id (id)}<option value={id} selected={id === n.jump}>{id}</option>{/each}
  </select></label>
{#if bad}<p class="say bad">✖ {t('autoBad', n.jump)}</p>
{:else if other && how !== 'lost'}<p class="say info">{t('autoRsv', targetLabel(n.jump, t))}</p>{/if}
{#if hasNode(dlg.doc, n.jump) && isEmptyNode(dlg.doc.nodes[n.jump])}<p class="say bad">✖ {t('tr_r_empty', n.jump)}</p>{/if}
{#if how === 'lost'}<p class="say bad">✖ {t('auto_lost')}</p>
{:else if how === 'flash'}<p class="say warn">⚠ {t(n.opts.length ? 'auto_flash_opts' : 'auto_flash')}</p>
{:else if how === 'nowhere'}<p class="say bad">✖ {t('auto_nowhere')}</p>
{:else if how === 'ok'}<p class="say">✔ {t('auto_ok')}</p>{/if}
{#if n.jump && n.opts.length && how !== 'lost'}<p class="say bad">✖ {t('autoWarn')}</p>{/if}
{#if screen && how !== 'lost'}<p class="say warn">⚠ {t('auto_screen')}</p>{/if}
