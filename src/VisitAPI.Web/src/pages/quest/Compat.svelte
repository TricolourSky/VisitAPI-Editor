<script>
  import { Q, touch, del, qtrader, qmap, zhUI } from '../../shared/quest/index.js';
  import { ui as prefs } from '../../lib/prefs.svelte.js';
  import { menu, closeMenu, toggle, M } from './menu.svelte.js';
  import { P } from './page.svelte.js';
  import PRow from './PRow.svelte';
  import Menu from './Menu.svelte';
  import { t } from './copy.js';

  let { q } = $props();
  const els = () => Q.links?.native?.elements || [];
  const dname = d => zhUI() ? d.zh || d.en : d.en || d.zh;
  const dlgName = id => { const d = els().find(x => x.id === id); return d ? dname(d) || id.slice(0, 8) + '…' : id ? id.slice(0, 8) + '…' : t('q_inv_dlg_none'); };
  const V = $derived.by(() => {
    Q.rev; prefs.lang;
    const vx = q.visitapi || {}, c = q.mailSettings || {}, sv = vx.setVariables && typeof vx.setVariables === 'object' && !Array.isArray(vx.setVariables) ? vx.setVariables : {};
    return {c, trader:c.dialogueTraderId ?? c.fromTraderId, maps:Array.isArray(vx.unlockLocations) ? vx.unlockLocations : [], reply:['ViaRadio', 'ViaNotebook'].includes(c.entryPoint),
      state:vx.autoStart === true ? t('q_inv_auto') : c.isEnabled !== true ? t('q_inv_off') : '',
      vars:Object.entries(sv).flatMap(([st, m]) => m && typeof m === 'object' ? Object.entries(m).map(([v, n]) =>
        `${['Started', 'Success', 'Fail'].includes(st) ? t('q_note_' + st) : st} ${String(v).slice(0, 8)}… = ${JSON.stringify(n)}`) : [`${st} ?`]),
      kept:JSON.stringify({mailSettings:q.mailSettings, visitapi:q.visitapi, rewards:q.rewards, notes:q.notes}, null, 2)};
  });
  const ms = () => (q.mailSettings ??= {});
  const traders = () => (Q.db.traders || []).map(x => ({a:x.id, n:qtrader(x.id)}));
  const pickCall = () => toggle('call', () => menu('call', t('q_p_trader'), traders(), null, id => { ms().dialogueTraderId = id; ms().isEnabled = true; closeMenu(); touch(); }));
  const pickFrom = () => toggle('invfrom', () => menu('invfrom', t('q_m_invfrom'), traders(), q.mailSettings?.fromTraderId, id => {
    const c = ms(); c.fromTraderId = id; if (c.dialogueId && !els().some(d => d.id === c.dialogueId && d.trader === id)) delete c.dialogueId; closeMenu(); touch(); }));
  const pickDlg = () => toggle('invdlg', () => menu('invdlg', t('q_m_invdlg'), [{a:'', n:t('q_inv_dlg_none')},
    ...els().filter(d => d.trader === V.c.fromTraderId).map(d => ({a:d.id, n:dname(d) || d.id.slice(0, 8)}))], V.c.dialogueId || '', id => {
    const c = ms(); if (id) c.dialogueId = id; else delete c.dialogueId; closeMenu(); touch(); }));
  const addMap = () => toggle('maps', () => menu('maps', t('q_maps_unlock'), (Q.db.maps || []).filter(m => /^[0-9a-f]{24}$/i.test(m.id) && !V.maps.includes(m.id)).map(m => ({a:m.id, n:qmap(m.id)})), null, id => {
    ((q.visitapi ??= {}).unlockLocations ??= []).push(id); closeMenu(); touch(); }));
  const dropMap = i => { const L = q.visitapi.unlockLocations; L.splice(i, 1); if (!L.length) del(q, 'visitapi.unlockLocations'); touch(); };
  const goText = () => { P.sheet = 'card'; P.mail = '__invite'; setTimeout(() => document.querySelector('[data-f="__invite"]')?.focus(), 60); };
</script>

<PRow label={t('q_call')} hint="q_call">
  <button class="pv sw" type="button" data-call-enable aria-pressed={V.c.isEnabled === true} onclick={() => { ms().isEnabled = q.mailSettings.isEnabled !== true; touch(); }}>{t(V.c.isEnabled === true ? 'q_on' : 'q_off')}</button>
  <button class="pv" type="button" data-compat-trader="call" aria-expanded={M.at === 'call'} onclick={pickCall}>{V.trader ? qtrader(V.trader) : t('q_ro_empty')}</button>
</PRow>
<Menu at="call" />
{#if V.vars.length}<PRow label={t('q_setvars')} hint="q_setvars">{#each V.vars as s}<span class="pv ro">{s}</span>{/each}</PRow>{/if}
<PRow label={t('q_maps_unlock')} hint="q_maps_unlock">
  {#each V.maps as id, i}<button class="pv" type="button" data-unlock-map-del={i} onclick={() => dropMap(i)}>{qmap(id)} ×</button>{/each}
  <button class="pv" type="button" data-unlock-map-add aria-expanded={M.at === 'maps'} onclick={addMap}>＋</button>
</PRow>
<Menu at="maps" />
<h5 class="ids" data-sec="q_invite">{t('q_invite')}</h5>
<p class="tn">{t('q_invite_d')}{#if V.state} <b>{V.state}</b>{/if}</p>
<PRow label={t('q_inv_from')} hint="q_inv_from">
  <button class="pv" type="button" data-inv-from aria-expanded={M.at === 'invfrom'} onclick={pickFrom}>{V.c.fromTraderId ? qtrader(V.c.fromTraderId) : t('q_ro_empty')}</button>
</PRow>
<Menu at="invfrom" />
<PRow label={t('q_inv_entry')} hint="q_inv_entry">
  {#each ['InLobby', 'ViaRadio'] as e}<button class="pv sw" type="button" data-inv-entry={e} aria-pressed={(e === 'ViaRadio') === V.reply} onclick={() => { ms().entryPoint = e; touch(); }}>{t(e === 'ViaRadio' ? 'q_inv_reply' : 'q_inv_visit')}</button>{/each}
</PRow>
{#if V.reply}
  <PRow label={t('q_inv_dlg')} hint="q_inv_dlg"><button class="pv" type="button" data-inv-dlg aria-expanded={M.at === 'invdlg'} onclick={pickDlg}>{dlgName(V.c.dialogueId)}</button></PRow>
  <Menu at="invdlg" />
{/if}
<PRow label={t('q_inv_text')} hint="q_inv_text"><button class="pv" type="button" data-inv-text onclick={goText}>{t('q_inv_text_go')}</button></PRow>
<details class="kept"><summary>{t('q_preserved')}</summary><pre>{V.kept}</pre></details>

<style>
  .ids{margin:18px 0 4px;font:600 12.5px/1 var(--f-zhs);letter-spacing:.16em;color:var(--fg)}
  .tn{margin:0 0 4px;font:12px/1.55 var(--f-zh);color:var(--fg3)}
  .tn b{color:var(--warn)}
  .sw[aria-pressed="true"]{background:var(--tag);color:var(--tag-ink);box-shadow:none}
  .kept{margin-top:12px;font:12px/1.5 var(--f-zh);color:var(--fg3)}
  .kept summary{cursor:pointer}
  .kept pre{max-height:320px;overflow:auto;margin:8px 0 0;padding:10px;background:var(--ink2);font:11px/1.5 var(--f-mono);color:var(--fg2);white-space:pre-wrap;overflow-wrap:anywhere}
</style>
