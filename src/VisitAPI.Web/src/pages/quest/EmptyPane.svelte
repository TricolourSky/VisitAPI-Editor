<svelte:options runes />
<script>
  import { Q } from '../../shared/quest/index.js';
  import { M, toggle } from './menu.svelte.js';
  import { newQuest, libSwitchAsk, reloadAsk } from './page.svelte.js';
  import Form from './Form.svelte';
  import Menu from './Menu.svelte';
  import { t } from './copy.js';
</script>

<Form cap="WORK ORDER" title={t('q_e_new_title')} tag="EMPTY">
  <p class="note">{t('q_e_new_note')}</p>
  <p class="cur">{t('q_root_cur', Q.db.dir || '—')}</p>
  <h4>{t('q_e_new_do')}</h4>
  <div class="st"><span class="n">01</span><span>{t('q_e_new_step')}</span>
    <button type="button" id="qNewEmpty" class="ink" aria-expanded={M.at === 'empty'} onclick={() => toggle('empty', () => newQuest('empty'))}>{t('q_g_add')}</button></div>
  <Menu at="empty" />
  <div class="st"><span class="n">02</span><span>{t('q_e_new_move')}</span><button type="button" id="qRootAgain" onclick={() => libSwitchAsk(false)}>{t('q_root_use')}</button></div>
  <div class="st"><span class="n">03</span><span>{t('q_e_new_reload')}</span><button type="button" id="qReloadEmpty" onclick={reloadAsk}>{t('q_reload')}</button></div>
</Form>

<style>
  .note{margin:16px 0 0;font:13px/1.85 var(--f-zh);color:var(--fg2)}
  .cur{margin:10px 0 0;font:500 11.5px/1.5 var(--f-mono);color:var(--fg3);word-break:break-all}
  h4{margin:26px 0 8px;padding-bottom:6px;border-bottom:1px solid var(--line2);font:600 14px/1.3 var(--f-zhs);letter-spacing:.16em}
  .st{display:grid;grid-template-columns:auto minmax(0,1fr) auto;align-items:center;gap:14px;padding:11px 0;border-bottom:1px dashed var(--line2);font:13px/1.6 var(--f-zh)}
  .st .n{font:400 26px/1 var(--f-serif);color:var(--fg3)}
  .st button{height:32px;padding:0 14px;box-shadow:inset 0 0 0 1px var(--line3);font:600 12px/1 var(--f-zh);color:var(--fg);white-space:nowrap}
  .st button:hover{color:var(--acc-hi);box-shadow:inset 0 0 0 1px var(--acc)}
  .st button.ink{background:var(--tag);color:var(--tag-ink);box-shadow:none}
  .st button.ink:hover{filter:brightness(1.15);color:var(--tag-ink)}
</style>
