<script>
  import { dlg } from '../../lib/dialogue.svelte.js';
  import { qref, qlist, qname } from '../../lib/questref.svelte.js';
  import { load as loadQuests } from '../../shared/quest/index.js';
  import { drawerNew, drawerEdit } from '../drawer/qdraw.svelte.js';
  import { t } from '../copy.js';

  let { value = '', onpick, none = '', act = '' } = $props();
  let manual = $state(false), typed = $state('');
  loadQuests();
  const list = $derived(qlist(dlg.doc?.trader));
  const known = $derived(!!value && !!qref.lib?.quests?.[value]);
  function pick(e){
    const v = e.currentTarget.value;
    if (v === '@manual' || v === '@new') e.currentTarget.value = value || '';
    if (v === '@manual'){ manual = true; typed = value || ''; return; }
    if (v === '@new') return drawerNew(onpick, act);
    if (v || none) onpick(v);
  }
  const enter = e => {
    const v = typed.trim(); if (e.key !== 'Enter' || !v) return;
    manual = false;
    onpick(/^[0-9a-fA-F]{24}$/.test(v) ? v.toLowerCase() : dlg.doc?.alias?.[v] ?? v);
  };
</script>

{#if !qref.lib}
  <p class="sh-note">{t('q_load')}</p>
{:else}
  <span class="qp">
    <select class="inp" onchange={pick} aria-label={t('pickQ')}>
      {#if none}<option value="" selected={!value}>{none}</option>{:else if !value}<option value="" selected disabled>{t('pickQ')}</option>{/if}
      {#if value && !known}<option value={value} selected>…{value.slice(-6)}</option>{/if}
      {#each list as [id] (id)}<option value={id} selected={id === value}>{qname(id)}</option>{/each}
      {#if act && qref.lib?.ok}<option value="@new">{t('qd_newopt')}</option>{/if}
      <option value="@manual">{t('qd_manual')}</option>
    </select>
    {#if known}<button class="qed" type="button" title={t('qd_open')} aria-label={t('qd_open')} onclick={() => drawerEdit(value)}>✎</button>{/if}
  </span>
  {#if qref.lib && !qref.lib.ok}<p class="sh-note">{t('m_qid_nodb')}</p>{:else if qref.lib && !list.length}<p class="sh-note">{t('m_qid_empty')}</p>{/if}
  {#if manual}<input class="inp qd-man" bind:value={typed} onkeydown={enter} placeholder={t('qd_manual_ph')} spellcheck="false" />{/if}
{/if}

<style>
  .qp{display:flex;gap:6px;min-width:0}
  .qp select{flex:1;min-width:0}
  .qed{flex:none;width:32px;box-shadow:inset 0 0 0 1px var(--line2);font:600 13px/1 var(--f-ui);color:var(--fg2)}
  .qed:hover{color:var(--acc-hi);box-shadow:inset 0 0 0 1px var(--acc)}
  .qd-man{margin-top:6px}
</style>
