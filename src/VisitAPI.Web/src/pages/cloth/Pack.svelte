<script>
  import Board from './Board.svelte';
  import { cloth } from './cloth.svelte.js';
  import { BPARTS, btype, cus, cusN, issueText, mix, modName, slotOf, stateOf, wname } from './rules.js';
  import { ui } from '../../lib/prefs.svelte.js';
  import { t } from './copy.js';

  const f = $derived(cloth.file), bd = $derived(cloth.bd), ty = $derived(btype(cloth.cur));
  const keep = $derived(Object.keys(f).filter(k => k !== 'appearance').join(' · '));
  const none = $derived(!BPARTS.some(k => Object.keys(slotOf(f, k)).length));
  const iss = $derived((bd.issues || []).filter(x => x.code !== 'bot_empty' && (x.questId === cloth.cur || !bd.files[x.questId])));
  const nErr = $derived((bd.issues || []).filter(x => x.level === 'err').length), nAll = $derived((bd.issues || []).length);
  const what = k => { const c = cus(f, cloth.wear, k); return c ? wname(c.w, ui.lang) : t('frDef'); };
  const part = k => t('frP_' + k);
</script>

<div class="fr-pack">
  <div class="fr-top">
    <div class="fr-k"><div class="fr-kl"><span class="tag">SEC 02</span><span class="tag-sub">TECH PACK · {t('frPack')}</span></div><h2>{ty}</h2></div>
    <div class="fr-cnt"><small>{t('frChanged', cusN(f, cloth.wear))}</small>
      <span>{#each BPARTS as k (k)}<i class={stateOf(f, cloth.wear, k)} title={part(k)}></i>{/each}</span></div>
    <div class="fr-file">
      <b title={bd.dir}>MOD · {modName(bd.dir)}</b><span>{'CustomBotLoadouts\\' + cloth.cur}</span>
      <span class="iss" class:err={nErr} data-tour="b_bad">{t('frIssues', nErr, nAll - nErr)}</span>
      {#if keep}<span>{t('frKeepX', keep)}</span>{/if}
      {#if none}<span class="note">{t('frEmptyBot', ty)}</span>{/if}
      {#each iss.slice(0, 3) as x, i (i)}<span class="note {x.level}">{issueText(t, x)}</span>{/each}
      {#if iss.length > 3}<span class="note" title={iss.slice(3).map(x => issueText(t, x)).join('\n')}>{t('frMore', iss.length - 3)}</span>{/if}
    </div>
  </div>
  {#each mix(f, cloth.wear) as [a, b] (a + b)}
    <div class="fr-badbar" role="alert"><b>{t('frBadT', part(a), part(b))}</b><p>{t('frBadD')}<br><code>{t('frBadNow', part(a), what(a), part(b), what(b))}</code></p></div>
  {/each}
  <Board />
</div>

<style>
  .fr-pack{position:relative;min-width:0;min-height:0;overflow:auto;padding:22px 30px 34px 52px}
  .fr-top{display:flex;align-items:flex-end;gap:22px;margin-bottom:6px}
  .fr-k{display:grid;gap:8px;min-width:0}
  .fr-kl{display:flex;align-items:center}
  .fr-top h2{margin:0;font:italic 400 58px/.9 var(--f-serif);letter-spacing:-.01em;color:var(--fg);overflow-wrap:anywhere}
  .fr-cnt{flex:none;display:grid;gap:7px;padding-bottom:6px}
  .fr-cnt small{font:600 8.5px/1 var(--f-mono);letter-spacing:.2em;color:var(--fg3)}
  .fr-cnt span{display:flex;gap:4px}
  .fr-cnt i{width:14px;height:14px;box-shadow:inset 0 0 0 1px var(--line3)}
  .fr-cnt i.own{background:var(--acc);box-shadow:none}
  .fr-cnt i.bad{background:var(--bad);box-shadow:none}
  .fr-file{margin-left:auto;display:grid;gap:6px;justify-items:end;min-width:0;padding-bottom:6px;font:500 10.5px/1.3 var(--f-mono);color:var(--fg3);text-align:right}
  .fr-file b{font:700 8.5px/1 var(--f-mono);letter-spacing:.2em;color:var(--fg)}
  .fr-file .note{max-width:460px;font:12px/1.45 var(--f-zh)}
  .fr-file .iss{font:600 9px/1 var(--f-mono);letter-spacing:.16em;color:var(--fg3)}
  .fr-file .iss.err{color:var(--bad)}
  .fr-file .err{color:var(--bad)}
  .fr-file .warn{color:var(--warn)}
  .fr-badbar{display:flex;align-items:flex-start;gap:14px;margin:12px 0 0;padding:12px 16px;background:color-mix(in srgb,var(--bad) 8%,var(--plate));box-shadow:inset 3px 0 0 var(--bad)}
  .fr-badbar b{flex:none;font:700 13px/1.5 var(--f-zh);color:var(--bad)}
  .fr-badbar p{margin:0;font:12.5px/1.6 var(--f-zh);color:var(--fg2)}
  .fr-badbar code{font:500 11.5px/1.6 var(--f-mono);color:var(--fg)}
  @media (max-width:1180px){.fr-pack{overflow:visible}}
  @media (max-width:860px){.fr-pack{padding:18px 12px 24px}.fr-top{flex-wrap:wrap}.fr-file{margin-left:0;justify-items:start;text-align:left}}
</style>
