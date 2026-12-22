<script>
  import { shell } from '../../lib/shell.svelte.js';
  import { back, goBack } from './qdraw.svelte.js';
  import { t } from '../copy.js';

  $effect(() => { if (shell.page !== 'quest') back.node = null; });
</script>

{#if back.node != null && shell.page === 'quest'}
  <button class="dwback" type="button" onclick={goBack}>{t('qd_back')}</button>
{/if}

<style>
  .dwback{position:absolute;z-index:30;right:30px;bottom:48px;height:38px;padding:0 18px;background:var(--tag);color:var(--tag-ink);
    box-shadow:0 12px 30px var(--sh);font:700 13px/1 var(--f-zh);letter-spacing:.1em}
  .dwback:hover{filter:brightness(1.15)}
  :global(.motion) .dwback{animation:dwbIn .35s var(--ease) both}
  @keyframes dwbIn{from{opacity:0;transform:translateY(8px)}}
</style>
