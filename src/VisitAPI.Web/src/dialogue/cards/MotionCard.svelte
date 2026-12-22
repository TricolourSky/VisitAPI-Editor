<script>
  import { untrack } from 'svelte';
  import { dlg } from '../../lib/dialogue.svelte.js';
  import { moHas, moFind, moFmt, moBad, moHold, secOk } from '../../lib/motion.js';
  import { ui } from '../../lib/prefs.svelte.js';
  import { t } from '../copy.js';

  let { n } = $props();
  const mo = $derived(dlg.mo), name = $derived(dlg.doc.name || 'NPC');
  const at = untrack(() => ({own:!!n.voice && !!n.voiceSec, n:n.voice, s:n.voiceSec || '', anim:!!n.anim && !n.voice}));
  let tab = $state(at.anim ? 'anim' : 'voice'), q = $state(''), ownN = $state(at.own ? at.n : ''), ownS = $state(at.own ? at.s : '');
  const list = $derived(!mo ? [] : tab === 'anim' ? mo.anims : mo.voices);
  const hits = $derived.by(() => { const k = q.trim().toLowerCase(); return k ? list.filter(r => [r.id, ...r.zh, ...r.en].some(s => s.toLowerCase().includes(k))) : list; });
  const cur = $derived(tab === 'anim' ? n.anim : ownN.trim() ? '' : n.voice);
  const bad = $derived(['anim', 'voice'].map(k => moBad(mo, n, k, t)).filter(Boolean)), hold = $derived(moHold(mo, n));
  const words = r => ui.lang === 'en' ? r.en : r.zh;
  function cut(s){ const k = q.trim(), i = k ? s.toLowerCase().indexOf(k.toLowerCase()) : -1; return i < 0 ? [s, '', ''] : [s.slice(0, i), s.slice(i, i + k.length), s.slice(i + k.length)]; }
  function small(k, r){
    if (k === 'anim') return r ? t('mo_a_small', r.n, moFmt(r.sec)) : '';
    if (n.voiceSec) return t('mo_own_small', n.voiceSec);
    return r ? t('mo_sec', moFmt(r.sec)) + (words(r)[0] ? ' · ' + t('mo_said', words(r)[0]) : '') : ownN.trim() ? t('mo_own_nosec') : '';
  }
  function pick(id){
    if (tab === 'anim') n.anim = id || undefined;
    else { n.voice = id || undefined; n.voiceSec = undefined; ownN = ''; ownS = ''; }
  }
  function clear(k){ tab = k; if (k === 'anim') n.anim = undefined; else { n.voice = undefined; n.voiceSec = undefined; ownN = ''; ownS = ''; } }
  function own(){ n.voice = ownN.trim() || undefined; n.voiceSec = ownN.trim() && ownS.trim() || undefined; }
</script>

{#snippet mark(s)}{@const p = cut(s)}{p[0]}{#if p[1]}<mark>{p[1]}</mark>{p[2]}{/if}{/snippet}
<p class="sh-h4">{t('mo_now')}</p>
{#each ['anim', 'voice'] as k}
  {@const id = k === 'anim' ? n.anim : n.voice}
  <div class="mo-now" class:on={tab === k}>
    <button class="mo-tab" type="button" onclick={() => { tab = k; q = ''; }}><span class="lab">{t(k === 'anim' ? 'mo_anim' : 'mo_voice')}</span>
      <span class="val">{#if id}<b>{id}</b><small>{small(k, moFind(mo, k, id))}</small>{:else}<b class="none">{t('mo_none_v')}</b>{/if}</span></button>
    {#if id}<button class="mo-x" type="button" title={t('mo_x')} aria-label={t('mo_x')} onclick={() => clear(k)}>×</button>{/if}
  </div>
{/each}
{#if dlg.moBad}<p class="say bad">✖ {t('mo_load_bad', dlg.moBad)}</p>{/if}
{#if mo && !mo.stock}<p class="say info">{t('mo_custom')}</p>
{:else if mo}
  {#each bad as m}<p class="say bad">✖ {t(...m)}</p>{/each}
  {#if n.voice && n.voiceSec && !secOk(n.voiceSec)}<p class="say bad">✖ {t('mo_sec_bad', n.voice, n.voiceSec)}</p>
  {:else if ownN.trim() && moFind(mo, 'voice', ownN.trim())}<p class="say info">{t('mo_own_stock', ownN.trim(), name)}</p>
  {:else if !bad.length && (n.anim || n.voice)}<p class="say">{t('mo_hold', moFmt(hold[0]), t(hold[1] ? 'mo_hold_a' : 'mo_hold_v'))}</p>{/if}
  {#if !moHas(mo)}<p class="say info">{t('mo_none_stock', name)}</p>
  {:else}
    <div class="sw2 mo-tabs">
      {#each [['anim', 'mo_tab_a', mo.anims.length], ['voice', 'mo_tab_v', mo.voices.length]] as [k, l, c]}
        <button type="button" aria-pressed={tab === k} onclick={() => { tab = k; q = ''; }}>{t(l)}<i>{c}</i></button>
      {/each}
    </div>
    <input class="inp mo-q" type="search" placeholder={t(tab === 'anim' ? 'mo_q_a' : 'mo_q_v')} aria-label={t(tab === 'anim' ? 'mo_q_a' : 'mo_q_v')} bind:value={q}>
    <div class="mo-list">
      {#if !q.trim()}<button class="mo-row none" type="button" aria-pressed={!cur} onclick={() => pick('')}><span class="id">{t(tab === 'anim' ? 'mo_no_a' : 'mo_no_v')}</span></button>{/if}
      {#each hits as r (r.id)}
        {@const w = words(r)}
        <button class="mo-row" type="button" aria-pressed={r.id === cur} onclick={() => pick(r.id)}><span class="id">{@render mark(r.id)}</span>
          <span class="sec">{tab === 'anim' ? t('mo_used', r.n, moFmt(r.sec)) : t('mo_sec', moFmt(r.sec))}</span>
          <span class="ex">{#if tab === 'anim'}<em>{t('mo_used_in')}</em>{/if}{#if w.length}<q>{@render mark(w[0])}</q>{#if tab === 'anim' && w.length > 1}<em class="etc">{t('mo_etc')}</em>{/if}{:else}<em>{t('mo_nosub')}</em>{/if}</span></button>
      {/each}
      {#if !hits.length}<div class="mo-empty">{t('mo_empty', name, q.trim(), t(tab === 'anim' ? 'mo_k_a' : 'mo_k_v'))}</div>{/if}
    </div>
    <div class="mo-foot">
      <p class="sh-note">{t('mo_foot', name)}</p>
      <details class="sh-more" open={at.own}><summary>{t('mo_own')}<em>{t('mo_own_em')}</em></summary>
        <div><div class="mo-own">
          <input class="inp" placeholder={t('mo_own_n_ph')} aria-label={t('mo_own_n_ph')} value={ownN} oninput={e => { ownN = e.currentTarget.value; own(); }}>
          <input class="inp" class:bad={ownN.trim() && (ownS.trim() ? !secOk(ownS.trim()) : !moFind(mo, 'voice', ownN.trim()))} placeholder={t('mo_own_s_ph')}
            aria-label={t('mo_own_s_ph')} value={ownS} oninput={e => { ownS = e.currentTarget.value; own(); }}></div>
          <p class="sh-note">{t('mo_own_d', name)}</p></div>
      </details>
    </div>
  {/if}
{/if}

<style>
  .mo-now{display:grid;grid-template-columns:minmax(0,1fr) 24px;align-items:center;margin-bottom:5px;background:var(--paper);box-shadow:0 0 0 1px var(--line2)}
  .mo-now:hover{box-shadow:0 0 0 1px var(--line3)}
  .mo-now.on{box-shadow:0 0 0 2px var(--acc)}
  .mo-tab{display:grid;grid-template-columns:62px minmax(0,1fr);align-items:center;gap:8px;min-width:0;padding:7px 4px 7px 10px;text-align:left}
  .mo-tab .lab{font:600 10.5px/1.2 var(--f-zh);color:var(--fg3)}
  .mo-tab .val{min-width:0}
  .mo-tab b{display:block;font:600 12.5px/1.3 var(--f-mono);color:var(--fg);overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
  .mo-tab b.none{font:500 12px/1.3 var(--f-zh);color:var(--fg3)}
  .mo-tab small{display:block;margin-top:2px;font:500 11px/1.4 var(--f-zh);color:var(--fg3);overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
  .mo-x{width:24px;height:24px;display:grid;place-items:center;color:var(--fg3);font:14px/1 var(--f-ui)}
  .mo-x:hover{color:var(--bad)}
  .mo-tabs{margin-top:12px}
  .mo-tabs i{font:500 10px/1 var(--f-mono);font-style:normal;opacity:.75;margin-left:4px}
  .mo-q{margin-top:8px}
  .mo-list{display:grid;align-content:start;gap:4px;margin-top:8px;max-height:min(38vh,330px);overflow-y:auto;padding:2px 2px 2px 0}
  .mo-row{display:grid;grid-template-columns:minmax(0,1fr) auto;gap:2px 8px;width:100%;padding:7px 9px;text-align:left;background:var(--paper);box-shadow:0 0 0 1px var(--line2)}
  .mo-row:hover{box-shadow:0 0 0 1px var(--acc)}
  .mo-row[aria-pressed="true"]{box-shadow:0 0 0 2px var(--acc);background:rgba(var(--acc-rgb),.07)}
  .mo-row .id{font:600 12px/1.3 var(--f-mono);color:var(--fg);overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
  .mo-row[aria-pressed="true"] .id{color:var(--acc-hi)}
  .mo-row .sec{font:500 10.5px/1.3 var(--f-mono);color:var(--fg3);white-space:nowrap}
  .mo-row .ex{grid-column:1/-1;font:11.5px/1.5 var(--f-zh);color:var(--fg2)}
  .mo-row q{quotes:"「" "」"}
  :global(:root[lang="en"]) .mo-row q{quotes:"“" "”"}
  .mo-row em{font-style:normal;color:var(--fg3);margin-right:3px}
  .mo-row em.etc{margin-left:4px}
  .mo-row mark{background:rgba(255,215,106,.55);color:inherit}
  .mo-row.none{grid-template-columns:1fr}
  .mo-row.none .id{font:500 12px/1.3 var(--f-zh);color:var(--fg2)}
  .mo-empty{padding:14px 4px;font:12px/1.6 var(--f-zh);color:var(--fg3)}
  .mo-foot{margin-top:10px;padding-top:2px;border-top:1px solid var(--line)}
  .mo-own{display:grid;grid-template-columns:minmax(0,1fr) 78px;gap:6px}
</style>
