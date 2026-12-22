<script>
  import { Q, qloc, qname, setNoteText } from '../../shared/quest/index.js';
  import Editable from '../quest/Editable.svelte';
  import { pad2 } from '../../lib/pages.js';
  import { t } from './copy.js';

  let { ch, subs, act, st } = $props();
  const KEYS = ['Started', 'Success', 'Fail'];
  const R = $derived.by(() => { Q.rev; Q.lang;
    return [{q:ch, label:t('ch_label'), i:-1}, ...subs.map((s, i) => ({q:s, label:pad2(i + 1) + ' ' + qname(s), i}))]
      .map(r => ({...r, cells:KEYS.map(k => ({k, v:qloc(r.q.notes?.[k] || ''),
        lit:k === 'Started' ? st > 0 && r.i <= Math.max(act, 0) : k === 'Success' ? st === 2 || r.i < act : false}))})); });
</script>

{#each R as r (r.q._id)}
  <div class="cz-jr"><b title={r.label}>{r.label}</b>
    {#each r.cells as c}
      <div><small>{t('q_note_' + c.k)}</small><Editable cls="cz-jt{c.lit ? ' lit' : ''}" value={c.v} set={v => setNoteText(r.q, c.k, v)} ph={t('q_note_ph')} data-cnote="{r.q._id}|{c.k}" /></div>
    {/each}
  </div>
{/each}

<style>
  .cz-jr{display:grid;grid-template-columns:116px repeat(3,minmax(0,1fr));gap:8px;align-items:start;padding:7px 0;border-bottom:1px dashed var(--line2)}
  .cz-jr>b{font:600 12px/1.4 var(--f-zh);color:var(--fg2);overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
  .cz-jr>div{display:grid;gap:4px;min-width:0}
  .cz-jr small{font:600 8.5px/1 var(--f-zh);letter-spacing:.12em;color:var(--fg3)}
  .cz-jr :global(.cz-jt){min-height:36px;padding:6px 8px;background:var(--paper);box-shadow:inset 0 0 0 1px var(--line2);font:12px/1.5 var(--f-zh);color:var(--fg)}
  .cz-jr :global(.cz-jt:focus){box-shadow:inset 0 0 0 1px var(--acc)}
  .cz-jr :global(.cz-jt.lit){background:color-mix(in srgb,var(--acc) 8%,var(--paper));box-shadow:inset 0 0 0 1px var(--acc)}
  @media (max-width:860px){.cz-jr{grid-template-columns:minmax(0,1fr)}}
</style>
