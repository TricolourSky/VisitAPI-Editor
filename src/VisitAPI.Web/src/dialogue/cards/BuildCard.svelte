<script>
  import { dlg } from '../../lib/dialogue.svelte.js';
  import { build, buildState, buildErrors, buildWarnSplit, buildNow } from '../../lib/build.svelte.js';
  import { t } from '../copy.js';

  const r = $derived(build.last), s = $derived(buildState(r));
  const w = $derived(buildWarnSplit(r, dlg.path));
  const DIRS = ['dialogue', 'talk', 'finish', 'zones', 'confirm', 'standing', 'media', 'quests', 'fail', 'screens', 'scene', 'hints'];
  const sub = $derived(!r ? '' : s === 'skip' ? t('b_skip_' + r.skipped) : s === 'fail' ? r.failed : t('bc_' + s + '_d', r.scripts?.length ?? 0, r.pack || ''));
</script>

{#if !r}<p class="say info">{t('bc_none')}</p>
{:else}
  <div class="bt-tag {s}"><i class="eye"></i>
    <div class="k">BUILD · {build.at} · {r.pack || '—'}</div>
    <div class="v">{t('bc_' + s, buildErrors(r), w.mine, w.others)}</div>
    <div class="d">{sub}</div>
    {#if r.ok}
      <div class="ledger">{#each DIRS.filter(k => r.ledger?.[k]) as k}<div><span>{k}\ {t('bc_d_' + k)}</span><b>{r.ledger[k]}</b></div>{/each}</div>
      <p class="gen">{t('bc_gen')}</p>
    {:else if s === 'bad'}<div class="ledger"><div><span>{t('bc_game')}</span><b>{t('bc_kept')}</b></div></div>{/if}
  </div>
  {#if r.ok}<p class="sh-note">{t('bc_files', r.written, r.same, r.deleted)}</p>{/if}
  {#if buildErrors(r) || w.mine}<div class="sh-acts"><button class="lnk" type="button" onclick={() => { dlg.sheet = {kind:'issues', i:-1}; }}>{t('bc_iss')}</button></div>{/if}
{/if}
<p class="say info">{t('bc_restart')}</p>
<div class="sh-acts"><button class="lnk" type="button" disabled={build.running} onclick={buildNow}>{t(build.running ? 'bc_running' : 'bc_again')}</button></div>

<style>
  .bt-tag{position:relative;margin-top:14px;padding:14px 14px 12px 16px;background:var(--paper);box-shadow:0 0 0 1px var(--line2);border-left:3px solid var(--ok)}
  .bt-tag.warn{border-left-color:var(--warn)}
  .bt-tag.bad,.bt-tag.fail{border-left-color:var(--bad)}
  .bt-tag.skip{border-left-color:var(--line3)}
  .eye{position:absolute;right:12px;top:-6px;width:12px;height:12px;border-radius:50%;background:var(--plate);box-shadow:inset 0 0 0 2px var(--line3)}
  .eye::after{content:"";position:absolute;left:5px;bottom:100%;width:1px;height:14px;background:var(--line3)}
  .k{font:700 8.5px/1 var(--f-mono);letter-spacing:.2em;color:var(--fg3)}
  .v{margin-top:8px;font:800 15px/1.3 var(--f-zh);color:var(--fg)}
  .bad .v,.fail .v{color:var(--bad)}
  .warn .v{color:var(--warn)}
  .d{margin-top:6px;font:12px/1.6 var(--f-zh);color:var(--fg2)}
  .ledger{display:grid;gap:4px;margin-top:10px;padding-top:9px;border-top:1px dashed var(--line2)}
  .ledger div{display:flex;justify-content:space-between;gap:10px;font:500 11px/1.4 var(--f-mono);color:var(--fg2)}
  .ledger b{font-weight:700;color:var(--fg)}
  .gen{margin:9px 0 0;font:11px/1.5 var(--f-zh);color:var(--fg3)}
</style>
