<script>
  import NewBot from './NewBot.svelte';
  import { cloth } from './cloth.svelte.js';
  import { btype, cusN, mix, NICK, issueText } from './rules.js';
  import { t } from './copy.js';

  let q = $state(''), adding = $state(false);
  const bd = $derived(cloth.bd);
  const names = $derived(Object.keys(bd.files || {}));
  const shown = $derived(names.filter(n => !q.trim() || btype(n).toLowerCase().includes(q.trim().toLowerCase())));
  const problems = n => [...mix(bd.files[n], cloth.wear).map(([a, b]) => t('frBadT', t('frP_' + a), t('frP_' + b))),
    ...(bd.issues || []).filter(x => x.questId === n && x.level === 'err').map(x => issueText(t, x))];
  const open = n => { cloth.cur = n; adding = false; };
</script>

{#snippet hanger()}<svg viewBox="0 0 74 50" aria-hidden="true"><path class="hk" d="M37 25V14a5.5 5.5 0 1 1 10 3"/><path class="sh" d="M37 24 5 46h64z"/></svg>{/snippet}

<nav class="fr-rack" aria-label={t('frRack')} data-tour="b_who">
  <div class="fr-rk"><b>RACK</b><small>{t('frRack')}</small><span>{names.length + (bd.botTypes?.length ? ' / ' + bd.botTypes.length : '')}</span>
    <input type="search" bind:value={q} placeholder={t('frFindBot')} aria-label={t('frFindBot')} spellcheck="false" autocomplete="off" /></div>
  {#each shown as n (n)}
    {@const p = problems(n)}
    {@const ty = btype(n)}
    <button class="fr-bot" type="button" data-bot={n} aria-current={n === cloth.cur} title={[ty, ...p].join('\n')} onclick={() => open(n)}>
      {@render hanger()}<span class="tg"><b>{ty}</b><small>{NICK[ty] ? NICK[ty] + ' · ' : ''}{cusN(bd.files[n], cloth.wear)}/5</small>{#if p.length}<i></i>{/if}</span>
    </button>
  {/each}
  <button class="fr-bot add" type="button" aria-expanded={adding} onclick={() => { adding = !adding; }}>{@render hanger()}<span class="tg">{t('frNew')}</span></button>
</nav>
{#if adding}<NewBot onclose={() => { adding = false; }} />{/if}

<style>
  .fr-rack{grid-column:1/-1;position:relative;display:flex;align-items:flex-start;gap:4px;height:134px;padding:0 28px 0 196px;overflow-x:auto;overflow-y:hidden;border-bottom:1px solid var(--line2);
    background:linear-gradient(180deg,#f4f6fb,#a3abc0 55%,#6c758c) 0 24px/100% 7px no-repeat local,linear-gradient(180deg,rgba(20,28,60,.16),transparent) 0 31px/100% 5px no-repeat local}
  .fr-rk{position:absolute;left:52px;top:44px;display:grid;gap:7px;width:128px}
  .fr-rk b{display:flex;align-items:center;gap:7px;font:700 8.5px/1 var(--f-mono);letter-spacing:.24em}
  .fr-rk b::before{content:"";width:7px;height:7px;background:var(--acc)}
  .fr-rk small{font:500 11px/1 var(--f-zhs);letter-spacing:.3em;color:var(--fg2)}
  .fr-rk span{font:600 8.5px/1 var(--f-mono);letter-spacing:.16em;color:var(--fg3)}
  .fr-rk input{width:100%;height:24px;margin-top:2px;padding:0 7px;border:0;box-shadow:inset 0 0 0 1px var(--line3);background:var(--plate);font:11px/1 var(--f-ui);color:var(--fg);outline:0}
  .fr-rk input:focus{box-shadow:inset 0 0 0 1px var(--acc)}
  .fr-bot{position:relative;z-index:1;flex:none;display:grid;justify-items:center;min-width:104px;padding-top:9px;text-align:center}
  .fr-bot svg{width:74px;height:50px;overflow:visible;transform-origin:37px 6px}
  :global(.motion) .fr-bot:hover svg{animation:frSwing 1.3s ease-in-out}
  @keyframes frSwing{20%{rotate:5deg}45%{rotate:-3.5deg}70%{rotate:1.6deg}}
  .fr-bot .hk{fill:none;stroke:#646d84;stroke-width:2.4;stroke-linecap:round}
  .fr-bot .sh{fill:var(--plate);stroke:var(--fg2);stroke-width:1.6;stroke-linejoin:round}
  .fr-bot .tg{position:relative;display:grid;gap:4px;width:100%;margin-top:-3px;padding:6px 8px 7px;background:var(--plate);box-shadow:0 0 0 1px var(--line2),0 6px 14px var(--sh)}
  .fr-bot .tg b{font:600 12px/1 var(--f-mono);color:var(--fg);white-space:nowrap}
  .fr-bot .tg small{font:600 7.5px/1 var(--f-mono);letter-spacing:.06em;color:var(--fg3);white-space:nowrap;overflow:hidden;text-overflow:ellipsis}
  .fr-bot .tg i{position:absolute;right:-4px;top:-4px;width:9px;height:9px;border-radius:50%;background:var(--bad);box-shadow:0 0 0 2px var(--plate)}
  .fr-bot:hover .tg{box-shadow:0 0 0 1px var(--fg3),0 6px 14px var(--sh)}
  .fr-bot[aria-current="true"] .sh{fill:var(--acc);stroke:var(--acc-hi)}
  .fr-bot[aria-current="true"] .tg{background:var(--tag);box-shadow:0 8px 18px var(--sh)}
  .fr-bot[aria-current="true"] .tg b{color:var(--tag-ink)}
  .fr-bot[aria-current="true"] .tg small{color:color-mix(in srgb,var(--tag-ink) 65%,transparent)}
  .fr-bot.add .sh{fill:none;stroke-dasharray:4 3}
  .fr-bot.add .tg{background:none;box-shadow:inset 0 0 0 1px var(--line3);color:var(--fg2);font:600 11.5px/1.3 var(--f-zh)}
  .fr-bot.add:hover .tg,.fr-bot.add[aria-expanded="true"] .tg{color:var(--acc-hi);box-shadow:inset 0 0 0 1px var(--acc)}
</style>
