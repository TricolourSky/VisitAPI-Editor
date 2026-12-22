<script>
  import PageHead from './PageHead.svelte';
  import { t } from './lib/i18n.js';
  import { PAGE_EN, secNo } from './lib/pages.js';

  let { page, hidden } = $props();
</script>

<section class="page" {hidden} aria-label={t('nav_' + page)}>
  <PageHead no={secNo(page)} cap={PAGE_EN[page] + ' · NOT MOVED YET'} title={t('nav_' + page)} sub={t('todo_t')} />
  <section class="pcard todo">
    <div class="pc-hd"><b>{PAGE_EN[page]}</b><small>{t('todo_t')}</small><span>REF.{secNo(page)}0</span></div>
    <div class="prow"><div class="lb"><span>{t('todo_d', t('nav_' + page))}</span></div></div>
  </section>
</section>

<style>
  .todo{max-width:760px}
</style>
