<script>
  import { Q, touch, curQuest, qtext, qsetText, qtrader, mailQuiet, dig } from '../../shared/quest/index.js';
  import { P } from './page.svelte.js';
  import Editable from './Editable.svelte';
  import { t } from './copy.js';

  let { h = null } = $props();
  const MSGS = [{f:'successMessageText', n:'q_msg_success', tip:'q_tipm_success', req:true}, {f:'failMessageText', n:'q_msg_fail', tip:'q_tipm_fail'},
    {f:'startedMessageText', n:'q_msg_started', tip:'q_tipm_started'}, {f:'changeQuestMessageText', n:'q_msg_change', tip:'q_tipm_change'},
    {f:'__invite', n:'q_msg_invite', tip:'q_tipm_invite'}];
  const LINES = [{f:'acceptPlayerMessage', n:'q_line_accept'}, {f:'declinePlayerMessage', n:'q_line_decline'}, {f:'completePlayerMessage', n:'q_line_complete'}];
  const V = $derived.by(() => {
    Q.rev; Q.lang;
    const q = curQuest(), m = MSGS.find(x => x.f === P.mail) || MSGS[0], c = q.mailSettings || {}, inv = m.f === '__invite';
    return {q, m, inv, quiet:mailQuiet(q, m.f), text:qtext(q, m.f), has:Object.fromEntries([...MSGS, ...LINES].map(x => [x.f, !!qtext(q, x.f).trim()])),
      lines:LINES.map(l => ({...l, v:qtext(q, l.f)})), from:qtrader(inv && c.fromTraderId || q.traderId), to:t('q_to_player'),
      live:c.isEnabled === true && /^[0-9a-f]{24}$/i.test(c.fromTraderId || '') && dig(q, 'visitapi.autoStart') !== true,
      reply:['ViaRadio', 'ViaNotebook'].includes(c.entryPoint)};
  });
  const write = f => v => { qsetText(V.q, f, v); touch(); };
</script>

<div class="mailpane" style:height={h ? h + 'px' : null}>
  <div class="qstates" role="tablist">
    {#each MSGS as m}<button type="button" role="tab" data-msg={m.f} aria-selected={P.mail === m.f} title={t(m.tip)} onclick={() => { P.mail = m.f; }}>{t(m.n)}{#if V.has[m.f]}<i></i>{/if}</button>{/each}
    <button type="button" role="tab" data-msg="lines" aria-selected={P.mail === 'lines'} title={t('q_tipm_lines')} onclick={() => { P.mail = 'lines'; }}>{t('q_msg_lines')}{#if LINES.some(l => V.has[l.f])}<i></i>{/if}</button>
    <span class="sp"></span><span class="mtag">✉ MAIL / MESSAGE</span>
  </div>
  {#if P.mail === 'lines'}
    <p class="tfrom">{@html t('q_lines_note')}</p>
    <div class="lines">
      {#each V.lines as l}<div class="lrow"><b>{t(l.n)}</b><Editable cls="ln" value={l.v} set={write(l.f)} one ph={t('q_line_ph')} data-f={l.f} /></div>{/each}
    </div>
  {:else}
    <div class="tfrom">
      <span class="ntag"><b>{V.from}</b><i>TRADER</i></span><span class="chev"></span><span class="to">{V.to}</span>
      <i class="tip" title={t(V.m.tip)}>{V.m.req && Q.db.visitApiDb ? t('woM_successN') : t(V.m.tip)}</i><em>{t(V.m.n)}</em>
    </div>
    {#if V.inv}
      <div class="qinv" class:off={!V.live} title={t(V.live ? 'q_inv_prev' : 'q_inv_prev_off')}>
        <b>↰ {V.from}</b><span class="qinvt">{V.text || t('q_inv_notext')}</span><i>{t(V.reply ? 'q_inv_btn_reply' : 'q_inv_btn_visit')}</i></div>
    {/if}
    {#if V.quiet}<p class="quiet">{t('q_mail_quiet')}</p>
    {:else}<Editable cls={'tbody' + (V.m.req ? ' req' : '')} value={V.text} set={write(V.m.f)} ph={t(V.m.req ? 'q_ph_req' : 'q_ph_opt')} data-f={V.m.f} />{/if}
  {/if}
</div>

<style>
  .mailpane{flex:none;display:flex;flex-direction:column;height:232px;min-height:74px;background:var(--plate);box-shadow:0 0 0 1px var(--line2),0 14px 34px var(--sh);outline:1px dashed var(--line3);outline-offset:-6px}
  .qstates{flex:none;display:flex;align-items:stretch;height:30px;border-bottom:1px solid var(--line);overflow:hidden}
  .qstates button{position:relative;padding:0 12px;font:600 11.5px/1 var(--f-zh);letter-spacing:.06em;color:var(--fg2);white-space:nowrap;transition:background .15s,color .15s}
  .qstates button+button::before{content:"";position:absolute;left:0;top:8px;bottom:8px;width:1px;background:var(--line2)}
  .qstates button:hover{color:var(--fg);background:var(--ink2)}
  .qstates button[aria-selected="true"]{background:var(--tag);color:var(--tag-ink)}
  .qstates button[aria-selected="true"]::before,.qstates button[aria-selected="true"]+button::before{display:none}
  .qstates button i{display:inline-block;width:5px;height:5px;margin-left:6px;background:var(--acc);vertical-align:middle}
  .qstates button[aria-selected="true"] i{background:var(--tag-ink)}
  .sp{flex:1}
  .mtag{align-self:center;margin-right:12px;font:600 8px/1 var(--f-mono);letter-spacing:.22em;color:var(--fg3);white-space:nowrap}
  .tfrom{flex:none;display:flex;align-items:center;gap:8px;margin:8px 14px 4px;padding:7px 11px;background:color-mix(in srgb,var(--ink2) 55%,var(--plate));box-shadow:inset 0 0 0 1px var(--line);font:12.5px/1.4 var(--f-zh);color:var(--fg2)}
  .ntag{display:flex;align-items:center;gap:8px;height:22px;padding:0 8px;background:var(--nametag);box-shadow:inset 0 0 0 1px var(--navy);white-space:nowrap}
  .ntag b{font:600 13px/1 var(--f-serif);letter-spacing:.18em;color:var(--navy)}
  .ntag i{font:500 8.5px/1 var(--f-mono);font-style:normal;letter-spacing:.1em;color:var(--fg2)}
  .chev{flex:none}
  .to{flex:none;font-weight:600;color:var(--fg)}
  .tip{flex:1;min-width:0;font-style:normal;font-size:11.5px;color:var(--fg3);white-space:nowrap;overflow:hidden;text-overflow:ellipsis}
  .tfrom em{flex:none;font:600 9px/1 var(--f-mono);font-style:normal;letter-spacing:.14em;color:var(--fg3)}
  .mailpane :global(.tbody){flex:1;min-height:40px;margin:0 14px 14px;padding:10px 14px;overflow:auto;background:color-mix(in srgb,var(--ink2) 55%,var(--plate));box-shadow:inset 3px 0 0 var(--line2),inset 0 0 0 1px var(--line);font:13px/1.9 var(--f-zh);color:var(--fg)}
  .mailpane :global(.tbody.ed:focus){box-shadow:inset 3px 0 0 var(--acc),inset 0 0 0 1px var(--line);background:var(--plate)}
  .mailpane :global(.tbody.req:empty::before){color:var(--bad)}
  .quiet{flex:1;margin:0 14px 14px;padding:10px 14px;background:color-mix(in srgb,var(--ink2) 55%,var(--plate));font:12px/1.6 var(--f-zh);color:var(--warn)}
  .lines{flex:1;min-height:0;overflow:auto;padding:0 14px 10px}
  .lrow{display:grid;grid-template-columns:96px minmax(0,1fr);align-items:center;gap:12px;margin-bottom:2px;padding:6px 11px;background:color-mix(in srgb,var(--ink2) 55%,var(--plate));box-shadow:inset 0 0 0 1px var(--line)}
  .lrow b{font:600 12px/1.5 var(--f-zh);color:var(--fg2)}
  .lrow :global(.ln){min-height:1.6em;font:12.5px/1.6 var(--f-zh);color:var(--fg)}
  .qinv{flex:none;display:flex;align-items:center;gap:12px;margin:0 14px 8px;padding:8px 12px;background:linear-gradient(90deg,#15161a 0%,#2a2620 60%,#6d5a2c 100%);color:#efe6cf;font:12px/1.4 var(--f-zh)}
  .qinv b{flex:none;font-weight:700}
  .qinv .qinvt{flex:1;min-width:0;overflow:hidden;text-overflow:ellipsis;white-space:nowrap;opacity:.9}
  .qinv i{flex:none;padding:3px 10px;box-shadow:inset 0 0 0 1px #d6b65c;font:700 10px/1 var(--f-mono);font-style:normal;letter-spacing:.14em;color:#f1d27a}
  .qinv.off{opacity:.45;filter:grayscale(.6)}
  @media (max-width:860px){.qstates{overflow-x:auto}.qstates button{padding:0 9px}.tip{display:none}}
</style>
