<script>
  import Ticket from './Ticket.svelte';
  import { PAGE_EN } from '../../lib/pages.js';
  import { t } from './copy.js';

  let { rack, sw, ondone } = $props();
</script>

<section class="ck-rack" aria-label={t('ckK_' + rack.k)}>
  <div class="ck-rh"><b>{t('ckK_' + rack.k)}</b><small>{PAGE_EN[rack.k]}</small><span>{rack.list.length || ' '}</span></div>
  <div class="ck-hooks" aria-hidden="true"></div>
  {#each rack.list as e (e.area + '|' + e.name)}
    <Ticket {e} swapped={sw[e.area + '|' + e.name] === e.stamp} {ondone} />
  {:else}
    <div class="ck-none">{t(rack.off ? 'bk_nodir' : 'ckNone')}</div>
  {/each}
</section>

<style>
  .ck-rack{min-width:0}
  .ck-rh{display:flex;align-items:baseline;gap:10px;padding-bottom:10px;border-bottom:3px solid var(--fg)}
  .ck-rh b{font:600 16px/1 var(--f-zhs);letter-spacing:.24em;color:var(--fg)}
  .ck-rh small{font:600 8px/1 var(--f-mono);letter-spacing:.2em;color:var(--fg3)}
  .ck-rh span{margin-left:auto;font:400 26px/1 var(--f-serif);color:var(--fg)}
  .ck-hooks{height:14px;background:radial-gradient(circle at 50% 0,var(--fg2) 3px,transparent 3.5px) 0 0/34px 14px repeat-x}
  .ck-none{padding:22px 14px;text-align:center;border:1px dashed var(--line3);font:12.5px/1.5 var(--f-zh);color:var(--fg3)}
</style>
