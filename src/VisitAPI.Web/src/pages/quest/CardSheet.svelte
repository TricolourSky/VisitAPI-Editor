<script>
  import { Q, touch, curQuest, qtext, qsetText, qmap, qtrader, loyaltyOf, gates, objText, rewText, ROMAN, mapMenu, llMenu } from '../../shared/quest/index.js';
  import { tokUrl } from '../../lib/api.js';
  import { M, ui, toggle, rowAt, addAt } from './menu.svelte.js';
  import { openImg } from './img.svelte.js';
  import Sec from './Sec.svelte';
  import Menu from './Menu.svelte';
  import ObjRow from './ObjRow.svelte';
  import Editable from './Editable.svelte';
  import { kindCode, rewCode } from './kinds.js';
  import { t } from './copy.js';

  const V = $derived.by(() => {
    Q.rev; Q.lang;
    const q = curQuest(), ll = loyaltyOf(q), g = gates(q);
    const card = (r, grp) => ({...rewText(r), code:rewCode(r), imp:grp === 'Success' && r.type === 'Experience' && r.isImportant === true});
    return {q, ll, n:g.length + (ll ? 1 : 0), map:qmap(q.location), trader:qtrader(q.traderId), type:q.type || 'Completion', desc:qtext(q, 'description'), img:q.image || '',
      gates:g.map(c => objText(c)), gear:(q.rewards?.Started || []).map(r => card(r, 'Started')), objs:q.conditions?.AvailableForFinish || [], rews:(q.rewards?.Success || []).map(r => card(r, 'Success'))};
  });
  const qimg = n => tokUrl('/qimg', {name:n});
  const setDesc = v => { qsetText(V.q, 'description', v); touch(); };
</script>

<div class="tmeta">
  <button class="wo-chip" type="button" data-map title={t('q_tip_map')} aria-expanded={M.at === 'map'} onclick={() => toggle('map', () => mapMenu(ui('map'), V.q))}><small>{t('q_meta_loc')}</small>{V.map}</button>
  <button class="wo-chip" type="button" data-ll title={t('q_tip_ll')} aria-expanded={M.at === 'll'} onclick={() => toggle('ll', () => llMenu(ui('ll'), V.q))}><small>{t('q_meta_ll')}</small>{V.ll ? ROMAN[V.ll] : '—'}</button>
  <span class="wo-chip" title={t('q_tip_start')}><small>{t('q_meta_start')}</small>{V.n ? t('q_start_n', V.n) : t('q_start_none')}</span>
  <span class="wo-chip" title={t('q_tip_qtrader')}><small>{t('q_meta_trader')}</small>{V.trader}</span>
  <span class="wo-chip"><small>{t('woType')}</small>{V.type}</span>
</div>
<div class="mn"><Menu at="map" /><Menu at="ll" /></div>
<div class="tbrief">
  <button class="plate" class:has={V.img} type="button" id="qimg" title={V.img || t('q_img')} style:background-image={V.img ? `url("${qimg(V.img)}")` : null} onclick={() => openImg('image')}>{V.img ? '' : t('q_img')}</button>
  <Editable cls="txt" value={V.desc} set={setDesc} ph={t('q_desc_ph')} data-f="description" />
</div>

<Sec title={t('q_sec_gate')} code="GATES" count={V.gates.length} at="gate" addT={t('q_add_cond')} add={() => addAt(V.q, 'gate', 'gate')}>
  {#each V.gates as g, i}
    <div class="wo-row gate"><span class="ty" title={g.kind}>{kindCode(g.kind)}</span><span class="tt">{g.text}</span>
      <button class="dots" type="button" data-menu="gate" data-i={i} aria-label={t('q_m_row')} aria-expanded={M.at === 'gate:' + i} onclick={() => rowAt(V.q, 'gate:' + i, 'gate', i)}>⋮</button></div>
    <Menu at={'gate:' + i} />
  {:else}<p class="wo-none">{t('q_e_gate')}</p>{/each}
</Sec>
<Sec title={t('q_sec_equip')} code="STARTING GEAR" count={V.gear.length} at="equip" addT={t('q_add')} add={() => addAt(V.q, 'equip', 'equip')}>
  {#if V.gear.length}
    <div class="tcards">
      {#each V.gear as r, i}
        <div class="tcard pre"><span class="ic">{r.code}</span><span class="tx"><span class="rl">{r.label}</span><span class="rv">{r.v}</span></span>
          <button class="dots" type="button" data-menu="rew" data-grp="Started" data-i={i} aria-label={t('q_m_row')} aria-expanded={M.at === 'rew:Started:' + i} onclick={() => rowAt(V.q, 'rew:Started:' + i, 'rew', i, 'Started')}>⋮</button></div>
        <Menu at={'rew:Started:' + i} />
      {/each}
    </div>
  {:else}<p class="wo-none">{t('q_e_equip')}</p>{/if}
</Sec>
<Sec title={t('q_sec_obj')} code="OBJECTIVES" count={V.objs.length} at="obj" addT={t('q_add_obj')} add={() => addAt(V.q, 'obj', 'obj')} tour="q_obj">
  {#each V.objs as c, i}<ObjRow q={V.q} {c} {i} />{:else}<p class="wo-none bad">{t('q_e_obj')}</p>{/each}
</Sec>
<Sec title={t('q_sec_rew')} code="REWARDS" count={V.rews.length} at="rew" addT={t('q_add_rew')} add={() => addAt(V.q, 'rew', 'rew')}>
  {#if V.rews.length}
    <div class="tcards">
      {#each V.rews as r, i}
        <div class="tcard"><span class="ic">{r.code}</span><span class="tx"><span class="rl">{r.label}{r.imp ? ' · ' + t('q_rew_imp') : ''}</span><span class="rv">{r.v}</span></span>
          <button class="dots" type="button" data-menu="rew" data-grp="Success" data-i={i} aria-label={t('q_m_row')} aria-expanded={M.at === 'rew:Success:' + i} onclick={() => rowAt(V.q, 'rew:Success:' + i, 'rew', i, 'Success')}>⋮</button></div>
        <Menu at={'rew:Success:' + i} />
      {/each}
    </div>
  {:else}<p class="wo-none">{t('q_e_rew')}</p>{/if}
</Sec>

<style>
  .tmeta{display:flex;flex-wrap:wrap;gap:2px;padding:10px 14px 0}
  .wo-chip{display:flex;align-items:center;gap:7px;height:28px;padding:0 11px;background:var(--p2);box-shadow:inset 0 0 0 1px var(--line);font:600 12px/1 var(--f-zh);color:var(--fg);white-space:nowrap;transition:box-shadow .2s,color .2s}
  .wo-chip small{font:600 8.5px/1 var(--f-mono);letter-spacing:.14em;color:var(--fg3)}
  span.wo-chip{color:var(--fg2);font-weight:500;cursor:help}
  button.wo-chip:hover,.wo-chip[aria-expanded="true"]{color:var(--acc-hi);box-shadow:inset 0 0 0 1px var(--acc)}
  .mn{padding:0 14px}
  .tbrief{display:flex;gap:14px;margin:8px 14px 4px;padding:11px;background:var(--p2);box-shadow:inset 0 0 0 1px var(--line)}
  .plate{flex:none;width:236px;height:134px;display:grid;place-items:center;padding:6px;background:var(--plate);box-shadow:inset 0 0 0 1px var(--line2);font:600 9px/1.4 var(--f-mono);letter-spacing:.14em;color:var(--fg3);text-align:center;
    background-image:repeating-linear-gradient(-45deg,rgba(48,63,104,.05) 0 4px,transparent 4px 11px)}
  .plate.has{background-size:cover;background-position:center;background-repeat:no-repeat}
  .plate:hover{box-shadow:inset 0 0 0 1px var(--acc);color:var(--acc-hi)}
  .tbrief :global(.txt){flex:1;min-width:0;margin:0;font:13px/1.85 var(--f-zh);color:var(--fg2)}
  .tx{min-width:0}
  @media (max-width:860px){.tbrief{flex-direction:column}.plate{width:100%;max-width:236px}}
</style>
