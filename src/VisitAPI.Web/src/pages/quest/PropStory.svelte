<script>
  import { Q, touch, dig, put, del, setWhen, makeChapter, qafter, qafterName, qtimed, qtimedName, hoursOf, chaptersOf, qname, qtrader, itemLabel,
    itemKind, traderItems, anyOfOn } from '../../shared/quest/index.js';
  import { go, confirmBox, sayBox } from '../../lib/shell.svelte.js';
  import { menu, closeMenu, toggle, M } from './menu.svelte.js';
  import PRow from './PRow.svelte';
  import IdRows from './IdRows.svelte';
  import Notes from './Notes.svelte';
  import Compat from './Compat.svelte';
  import Sec from './Sec.svelte';
  import Menu from './Menu.svelte';
  import Editable from './Editable.svelte';
  import { t } from './copy.js';

  let { q } = $props();
  const G = {start:[['visitapi.autoStart', 'q_vx_auto']], finish:[['visitapi.autoFinish', 'q_vx_autoFinish'], ['visitapi.dialogOnly', 'q_vx_dialogOnly'], ['visitapi.anyOf', 'q_vx_anyOf']],
    after:[['visitapi.unlockTraderOnReady', 'q_vx_unlock']], chapter:[['visitapi.chapter', 'q_vx_chapter']]};
  const V = $derived.by(() => {
    Q.rev; Q.lang;
    const v = p => dig(q, p);
    return {after:qafter(q) ? qafterName(q) : '', timed:qtimed(q) ? t('q_vx_timed_v', qtimedName(q), hoursOf(qtimed(q).availableAfter)) : '', unlock:v('visitapi.unlockTraderOnReady') === true,
      target:qtrader(v('visitapi.unlockTrader') || q.traderId), chaps:chaptersOf(q._id).map(c => ({id:c, n:qname(Q.db.quests[c])})), icon:v('visitapi.icon') || '',
      sw:Object.fromEntries([...Object.values(G).flat().map(([p]) => [p, v(p)]), ...['isStoryQuest', 'notDisplayedQuest'].map(f => [f, q[f]])]),
      start:(v('visitapi.startOnItems') || []).map(id => ({tag:t('q_it_item'), label:itemLabel(id)})),
      items:(v('visitapi.items') || []).map(id => ({tag:t('q_it_' + itemKind(id)), label:itemLabel(id)})),
      lock:(v('visitapi.lockTraders') || []).map(id => ({tag:t('q_tag_trader'), label:qtrader(id)})),
      unl:(v('visitapi.unlockDialogue') || []).map(id => ({tag:t('q_tag_trader'), label:qtrader(id)}))};
  });
  function flip(p){
    if (p === 'visitapi.anyOf') return flipAnyOf();
    const on = !dig(q, p);
    if (p === 'visitapi.autoStart') setWhen(q, dig(q, p) ? 'manual' : 'auto');
    else if (p === 'visitapi.chapter' && on) return makeChapter(q);
    else if (p.startsWith('visitapi.') && !on) del(q, p);
    else put(q, p, on);
    touch();
  }
  async function flipAnyOf(){
    const g = dig(q, 'visitapi.anyOf');
    if (g == null) return sayBox(t('q_vx_anyOf_how'));
    if (Array.isArray(g) && g.length && !await confirmBox(t('q_vx_anyOf_off', g.length))) return;
    del(q, 'visitapi.anyOf'); touch();
  }
  const anyOfNote = v => Array.isArray(v) ? (v.length ? t('q_grp_n', v.length) : '') : v != null && v !== false ? t('q_vx_anyOf_none') : '';
  const pickTarget = () => toggle('vxtrader', () => menu('vxtrader', t('q_m_vxtrader'), traderItems(), dig(q, 'visitapi.unlockTrader') || q.traderId, v => {
    if (v === q.traderId) del(q, 'visitapi.unlockTrader'); else put(q, 'visitapi.unlockTrader', v); closeMenu(); touch(); }));
  const setIcon = s => { const v = s.trim(); if (v) put(q, 'visitapi.icon', v); else del(q, 'visitapi.icon'); touch(); };
</script>

{#snippet sw(p, k)}
  {@const val = V.sw[p]}
  {@const any = p === 'visitapi.anyOf'}
  <PRow label={t(k)} code={p.replace('visitapi.', '')} hint={k} sw={p} on={any ? anyOfOn(val) : val === true} flip={() => flip(p)} extra={any ? anyOfNote(val) : ''} />
{/snippet}

<p class="tn">{t('q_vx_note')}</p>
<h5 class="g">{t('q_vx_g_flags')}</h5>
{@render sw('isStoryQuest', 'q_sw_isStoryQuest')}{@render sw('notDisplayedQuest', 'q_sw_notDisplayedQuest')}
<h5 class="g">{t('q_vx_g_start')}</h5>
{#each G.start as [p, k]}{@render sw(p, k)}{/each}
{#if V.after}<PRow label={t('q_vx_startAfter')} hint="q_vx_startAfter"><span class="pv ro">{V.after}</span></PRow><p class="no50">{t('q_no50', t('q_no50_after'))}</p>{/if}
{#if V.timed}<PRow label={t('q_vx_timed')} hint="q_vx_timed"><span class="pv ro">{V.timed}</span></PRow>{/if}
<IdRows {q} title={t('q_sec_start')} note={t('q_start_note')} warn={t('q_no50', t('q_no50_items'))} rows={V.start} kind="startitem" add="startitem" addT={t('q_add_item')} />
<h5 class="g">{t('q_vx_g_finish')}</h5>
{#each G.finish as [p, k]}{@render sw(p, k)}{#if p === 'visitapi.autoFinish'}<p class="no50">{t('q_no50', t('q_no50_fin'))}</p>{/if}{/each}
<h5 class="g">{t('q_vx_g_after')}</h5>
{#each G.after as [p, k]}{@render sw(p, k)}{/each}
{#if V.unlock}
  <PRow label={t('q_vx_target')} hint="q_vx_target"><button class="pv" type="button" data-vxtrader aria-expanded={M.at === 'vxtrader'} onclick={pickTarget}>{V.target}</button></PRow>
  <Menu at="vxtrader" />
{/if}
<IdRows {q} title={t('q_sec_lock')} note={t('q_lock_note')} rows={V.lock} kind="lock" add="lock" addT={t('q_add_trader')} />
<IdRows {q} title={t('q_sec_unlock')} note={t('q_unlock_note')} rows={V.unl} kind="unlock" add="unlock" addT={t('q_add_trader')} />
<h5 class="g">{t('q_vx_g_chapter')}</h5>
{#each G.chapter as [p, k]}{@render sw(p, k)}{/each}
{#each V.chaps as c}
  <PRow label={t('q_chap_in')} hint="q_chap_in"><button class="pv" type="button" data-gochap={c.id} onclick={() => { Q.chap = c.id; go('chapter'); }}>{c.n} →</button></PRow>
{/each}
<PRow label={t('q_vx_icon')} code="icon" hint="q_vx_icon"><Editable cls="pv edit" tag="span" value={V.icon} set={setIcon} one ph={t('q_vx_icon_ph')} data-vf="visitapi.icon" /></PRow>
<Notes {q} />
<IdRows {q} title={t('q_sec_items')} note={t('q_items_note')} rows={V.items} kind="item" add="item" addT={t('q_add_item')} />
<Sec title={t('q_compat')} code="1.3.4" fold="compat" open={false}><p class="tn">{t('q_compat_e')}</p><Compat {q} /></Sec>

<style>
  .tn{margin:0 0 4px;font:12px/1.55 var(--f-zh);color:var(--fg3)}
  .no50{margin:6px 0 2px;font:11.5px/1.5 var(--f-zh);color:var(--warn)}
  .g{display:flex;align-items:center;gap:8px;margin:22px 0 2px;font:600 12px/1 var(--f-zhs);letter-spacing:.2em;color:var(--fg2)}
  .g::before{content:"";width:6px;height:6px;background:var(--acc)}
</style>
