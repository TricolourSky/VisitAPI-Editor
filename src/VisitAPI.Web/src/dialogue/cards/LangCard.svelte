<script>
  import { dlg } from '../../lib/dialogue.svelte.js';
  import { LANGS } from '../../lib/dlg.js';
  import { docLangs } from '../../lib/dlgedit.js';
  import { t } from '../copy.js';

  const NAMES = {cz:'Čeština', en:'English', es:'Español', 'es-mx':'Español (MX)', fr:'Français', ge:'Deutsch', hu:'Magyar', it:'Italiano',
    jp:'日本語', kr:'한국어', pl:'Polski', po:'Português', ro:'Română', ru:'Русский', sk:'Slovenčina', tu:'Türkçe'};
  const have = $derived(new Set(docLangs(dlg.doc, dlg.added)));
  function add(l){ dlg.added.push(l); dlg.tl = l; dlg.sheet = null; }
</script>

<p class="sh-note" style="margin-top:2px">{t('lt_add_x')}</p>
<div class="lgrid">
  {#each LANGS.filter(l => l !== 'ch' && !have.has(l)) as l}<button class="lg" type="button" onclick={() => add(l)}><b>{l.toUpperCase()}</b><span>{NAMES[l]}</span></button>{/each}
</div>
<p class="sh-note">{t('lt_add_note')} {t('lt_no_ch')}</p>

<style>
  .lgrid{display:grid;grid-template-columns:repeat(3,minmax(0,1fr));gap:6px;margin-top:10px}
  .lg{display:grid;gap:5px;min-width:0;padding:9px 10px;text-align:left;background:var(--paper);box-shadow:0 0 0 1px var(--line2);transition:box-shadow .2s}
  .lg b{font:700 14px/1 var(--f-mono);letter-spacing:.06em;color:var(--fg)}
  .lg span{font:12px/1.2 var(--f-ui);color:var(--fg3);white-space:nowrap;overflow:hidden;text-overflow:ellipsis}
  .lg:hover{box-shadow:0 0 0 1px var(--acc)}
  .lg:hover b{color:var(--acc-hi)}
</style>
