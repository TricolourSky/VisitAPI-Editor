<script>
  import { Q, touch, qloc, setNoteText, itemLabel, dig } from '../../shared/quest/index.js';
  import { menu, closeMenu, ui, toggle, M } from './menu.svelte.js';
  import PRow from './PRow.svelte';
  import Menu from './Menu.svelte';
  import Editable from './Editable.svelte';
  import { t } from './copy.js';

  let { q } = $props();
  const KEYS = ['Started', 'Success', 'Fail'];
  const V = $derived.by(() => { Q.rev; Q.lang;
    return KEYS.map(k => { const id = q.notes?.[k];
      return {k, id, text:qloc(id || ''), links:id ? ((dig(q, 'visitapi.noteLinks') || {})[id] || []).map(l => ({type:['craft', 'offer'].includes(l.type) ? l.type : 'item', label:itemLabel(l.tpl)})) : []}; }); });
  const attach = (at, id) => toggle(at, () => menu(at, t('q_m_nltype'), ['item', 'craft', 'offer'].map(x => ({a:x, n:t('q_a_it_' + x)})), null, type => {
    closeMenu();
    ui(at).pick({title:t('q_add_note_item'), one:it => { const nl = ((q.visitapi ??= {}).noteLinks ??= {}); (nl[id] ??= []).push({type, tpl:it.id}); touch(); }});
  }));
  function unhang(id, i){
    const nl = q.visitapi?.noteLinks;
    if (!nl?.[id]) return;
    nl[id].splice(i, 1);
    if (!nl[id].length) delete nl[id];
    if (!Object.keys(nl).length) delete q.visitapi.noteLinks;
    touch();
  }
</script>

<h5 class="ids">{t('q_sec_notes')}</h5>
<p class="tn">{t('q_notes_note')}</p>
{#each V as n}
  <PRow label={t('q_note_' + n.k)} hint={'q_note_' + n.k}>
    <Editable cls="pv edit" tag="span" value={n.text} set={v => setNoteText(q, n.k, v)} ph={t('q_note_ph')} data-note={n.k} />
  </PRow>
  {#if n.id}
    {#each n.links as l, i}
      <div class="nl"><span class="ty">{t('q_it_' + l.type)}</span><span class="tt">{l.label}</span>
        <button class="x" type="button" data-nldel="{n.k}|{i}" aria-label={t('q_a_del')} onclick={() => unhang(n.id, i)}>✕</button></div>
    {/each}
    <div class="nl"><span></span><span></span><button class="ad" type="button" data-nladd={n.k} aria-expanded={M.at === 'note:' + n.k} onclick={() => attach('note:' + n.k, n.id)}>{t('q_add_note_item')}</button></div>
    <Menu at={'note:' + n.k} />
  {/if}
{/each}

<style>
  .ids{margin:18px 0 4px;font:600 12.5px/1 var(--f-zhs);letter-spacing:.16em;color:var(--fg)}
  .tn{margin:0 0 4px;font:12px/1.55 var(--f-zh);color:var(--fg3)}
  .nl{display:grid;grid-template-columns:70px minmax(0,1fr) auto;align-items:center;gap:10px;padding:6px 0 6px 18px;border-bottom:1px dashed var(--line)}
  .ty{justify-self:start;padding:3px 6px;box-shadow:inset 0 0 0 1px var(--fg2);font:600 10px/1 var(--f-zh)}
  .tt{font:12.5px/1.5 var(--f-zh)}
  .x{width:24px;height:24px;color:var(--fg3)}
  .x:hover{color:var(--bad)}
  .ad{height:24px;padding:0 9px;box-shadow:inset 0 0 0 1px var(--line3);font:600 11px/1 var(--f-zh);color:var(--fg)}
  .ad:hover,.ad[aria-expanded="true"]{color:var(--acc-hi);box-shadow:inset 0 0 0 1px var(--acc)}
</style>
