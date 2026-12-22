<script>
  import Kick from './Kick.svelte';
  import { go } from '../../lib/shell.svelte.js';
  import { SET, qState } from './env.js';
  import { t } from './copy.js';

  let { env } = $props();
  const steps = $derived([['mzS1', env?.ws.ok, SET.ws, ''], ['mzS2', env && qState(env) === 'ok', SET.q, env && qState(env) === 'nopack' ? t('mzS2np') : '']]);
</script>

<Kick main="WHAT IS THIS" />
<p class="mz-lede">{t('mzLede')}</p>
<button class="mz-more" type="button" onclick={() => go('help')}>{t('mzMore')}</button>
<Kick main={t('mzQuick')} cap={t('mzQuickC')} top />
<ol class="mz-steps" data-tour={env ? 'i_steps' : null}>
  {#each steps as [k, done, set, warn], i}
    <li class:done>
      <b>0{i + 1}</b><strong>{t(k)}</strong><span>{t(k + 'd')}</span>
      {#if done}<em>✓ {t(k + 'ok')}</em>{:else if env}{#if warn}<em class="warn">{warn}</em>{/if}<div><button class="pbtn" type="button" onclick={set}>{t('mzSet')}</button></div>{/if}
    </li>
  {/each}
  <li>
    <b>03</b><strong>{t('mzS3')}</strong><span>{t('mzS3d')}</span>
    <div>{#each ['dlg', 'chapter', 'quest'] as p}<button class="pbtn" type="button" onclick={() => go(p)}>{t('nav_' + p)}</button>{/each}</div>
  </li>
</ol>

<style>
  .mz-lede{margin:0;font:14px/1.85 var(--f-zh);color:var(--fg2)}
  .mz-lede::first-letter{float:left;margin:4px 10px 0 0;font:400 64px/.8 var(--f-serif);color:var(--fg)}
  :global(:root:lang(zh-CN)) .mz-lede::first-letter{font:600 50px/1 var(--f-zhs)}
  .mz-more{display:inline-block;margin-top:10px;font:600 12px/1.2 var(--f-zh);color:var(--acc-hi);border-bottom:1px solid currentColor}
  .mz-steps{margin:24px 0 0;padding:0;list-style:none}
  li{display:grid;grid-template-columns:44px 1fr;gap:4px 10px;padding:12px 0;border-top:1px solid var(--line2)}
  li>b{grid-row:span 3;font:400 34px/.9 var(--f-serif);color:var(--fg3)}
  li.done>b{color:var(--ok)}
  strong{font:600 13.5px/1.3 var(--f-zh);color:var(--fg)}
  span{font:12px/1.6 var(--f-zh);color:var(--fg3)}
  em{font:600 11px/1.4 var(--f-zh);font-style:normal;color:var(--ok)}
  em.warn{color:var(--warn)}
  li div{display:flex;flex-wrap:wrap;gap:6px;margin-top:4px}
</style>
