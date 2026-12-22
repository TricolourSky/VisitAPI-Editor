<script>
  import { Q, touch, curQuest, dig, qtext, qsetText, qtrader, traderFound, ackTrader, chaptersOf, typeMenu, sideMenu, traderMenu, anyOfOn } from '../../shared/quest/index.js';
  import { M, ui, toggle } from './menu.svelte.js';
  import Sec from './Sec.svelte';
  import PRow from './PRow.svelte';
  import Menu from './Menu.svelte';
  import Editable from './Editable.svelte';
  import PropStory from './PropStory.svelte';
  import Hint from './Hint.svelte';
  import { t } from './copy.js';

  const STOCK = ['restartable', 'instantComplete', 'secretQuest', 'isKey', 'canShowNotificationsInGame'];
  const VX = ['visitapi.autoStart', 'visitapi.autoFinish', 'visitapi.dialogOnly', 'visitapi.anyOf', 'visitapi.unlockTraderOnReady', 'visitapi.chapter'];
  const V = $derived.by(() => {
    Q.rev; Q.lang;
    const q = curQuest();
    return {q, id:Q.cur, found:traderFound(q.traderId), known:(Q.db.knownTraders || []).includes(q.traderId), trader:qtrader(q.traderId), note:qtext(q, 'note'),
      story:!!(q.isStoryQuest || q.notDisplayedQuest || Object.keys(q.visitapi || {}).length || chaptersOf(Q.cur).length),
      on:STOCK.filter(f => !!q[f]).length, vxOn:['isStoryQuest', 'notDisplayedQuest'].filter(f => !!q[f]).length
        + VX.filter(p => p === 'visitapi.anyOf' ? anyOfOn(dig(q, p)) : dig(q, p) === true).length};
  });
  const pick = (at, fn) => toggle(at, () => fn(ui(at), V.q));
  const setNote = v => { qsetText(V.q, 'note', v); touch(); };
</script>

<p class="note">{@html t('q_prop_note')}</p>
<Sec title={t('q_card_stock')} code="SPT" fold={'stock:' + V.id} open={!V.story} count={V.on}>
  <p class="tn">{t('q_card_stock_e')}</p>
  <h5 class="g">{t('q_sec_own')}</h5>
  <PRow label={t('q_p_type')} code="type" hint="q_p_type"><button class="pv" type="button" data-type aria-expanded={M.at === 'type'} onclick={() => pick('type', typeMenu)}>{V.q.type || 'Completion'}</button></PRow>
  <Menu at="type" />
  <PRow label={t('q_p_side')} code="side" hint="q_p_side"><button class="pv" type="button" data-side aria-expanded={M.at === 'side'} onclick={() => pick('side', sideMenu)}>{V.q.side || 'Pmc'}</button></PRow>
  <Menu at="side" />
  <PRow label={t('q_p_trader')} code="traderId" hint={V.found ? 'q_p_trader' : 'q_trader_ack'}>
    <button class="pv" type="button" data-trader aria-expanded={M.at === 'trader'} onclick={() => pick('trader', traderMenu)}>{V.trader}</button>
    {#if !V.found || V.known}<button class="pv" class:ack={!V.known} type="button" data-ack={V.q.traderId} onclick={() => ackTrader(V.q.traderId, !V.known)}>{V.known ? '✓ ' + t('q_trader_acked') : t('q_trader_ack')}</button>{/if}
  </PRow>
  <Menu at="trader" />
  <h5 class="g">{t('q_sec_sw')}</h5>
  {#each STOCK as f}
    <PRow label={t('q_sw_' + f)} code={f} hint={'q_sw_' + f} sw={f} on={!!V.q[f]} flip={() => { V.q[f] = !V.q[f]; touch(); }} />
  {/each}
  <h5 class="g">{t('q_sec_note')}</h5>
  <PRow label={t('q_p_note')} code="note" hint="q_p_note"><Editable cls="pv edit" tag="span" value={V.note} set={setNote} ph={t('q_p_note_ph')} data-f="note" /></PRow>
</Sec>
<Sec title={t('q_card_story')} code="VISITAPI" fold={'story:' + V.id} open={V.story} count={V.vxOn}>
  <p class="tn">{t('q_card_story_e')}</p>
  <PropStory q={V.q} />
</Sec>
<Sec title={t('q_sec_ro')} code="INFO">
  <div class="ro">
    <span>{t('q_ro_id')}</span><code>{V.q._id || V.id}</code>
    <span>{t('q_ro_file')}</span><code>{Q.db.owner[V.id] || '—'}</code>
    <span>{t('q_ro_status')}</span><code>{V.q.status ?? 0}</code>
    <span>{t('q_ro_dlgid')}</span><span><code>{V.q.dialogueId || t('q_ro_empty')}</code> <Hint k="q_ro_dlgid" /></span>
  </div>
</Sec>

<style>
  .note{margin:12px 14px 0;padding:10px 12px;border-left:2px solid var(--fg2);background:var(--ink2);font:12.5px/1.75 var(--f-zh);color:var(--fg2)}
  .tn{margin:0 0 4px;font:12px/1.55 var(--f-zh);color:var(--fg3)}
  .g{display:flex;align-items:center;gap:8px;margin:22px 0 2px;font:600 12px/1 var(--f-zhs);letter-spacing:.2em;color:var(--fg2)}
  .g::before{content:"";width:6px;height:6px;background:var(--acc)}
  .ack{box-shadow:inset 0 0 0 1px var(--warn);color:var(--warn)}
  .ro{display:grid;grid-template-columns:auto minmax(0,1fr);gap:8px 18px;align-items:baseline;font:12.5px/1.6 var(--f-zh);color:var(--fg2)}
  .ro code{font:500 11.5px/1.4 var(--f-mono);color:var(--fg);word-break:break-all}
</style>
