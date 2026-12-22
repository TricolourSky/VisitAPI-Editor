<script>
  import { GAME, langsOf, same, shownTo } from './rules.js';
  import { langName } from './words.js';
  import { ui } from '../../lib/prefs.svelte.js';
  import { t } from './copy.js';

  let { h } = $props();
  let pick = $state('ch'), run = $state(0);
  const tabs = $derived([...GAME, ...langsOf(h).filter(l => !GAME.includes(l))]);
  const lang = $derived(tabs.includes(pick) ? pick : 'ch'), v = $derived(shownTo(h, lang));
  const fall = $derived(same(lang, 'ch') ? '' : v.tl !== lang ? t('hnFall', langName(lang), langName(v.tl))
    : v.text && v.xl !== lang ? t('hnFallText', langName(lang), langName(v.xl)) : '');
</script>

<div class="hn-ph">
  <h4 class="hn-h"><i>◉</i>{t('hnPrev')}{#if ui.lang === 'zh'}<small>PREVIEW</small>{/if}</h4>
  <div class="hn-seg" role="group" aria-label={t('hnPrev')}>
    {#each tabs as l (l)}<button type="button" data-pl={l} aria-pressed={lang === l} onclick={() => { pick = l; }}>{same(l, 'ch') ? t('hnPl_ch') : t('hnPl_x', l.toUpperCase())}</button>{/each}
    <button class="go" type="button" data-act="run" title={t('hnRunD')} onclick={() => { run++; }}>{t('hnRun')}</button>
  </div>
</div>
<div class="hn-game" data-shown={v.tl}>
  <span class="xh"></span>
  <div class="hn-card"><b>{v.title.trim() || t('hnNoTitle')}</b>{#if v.text}<p>{v.text}</p>{/if}{#key run}<i class:run={run > 0} onanimationend={() => { run = 0; }}></i>{/key}</div>
  <span class="cap">{t('hnCap')}</span>
</div>
<p class="hn-note" data-fall={fall ? v.tl : ''}>{fall ? fall + ' ' : ''}{t('hnRunD')}</p>

<style>
  .hn-ph{display:flex;align-items:center;justify-content:space-between;gap:10px;flex-wrap:wrap;margin-top:14px}
  .hn-ph :global(h4.hn-h){margin:0}
  .hn-seg{display:flex;flex-wrap:wrap;box-shadow:inset 0 0 0 1px var(--line3)}
  .hn-seg button{height:28px;padding:0 10px;font:600 11.5px/1 var(--f-zh);color:var(--fg2);white-space:nowrap;transition:background .2s,color .2s}
  .hn-seg button[aria-pressed="true"]{background:var(--tag);color:var(--tag-ink)}
  .hn-seg button:not([aria-pressed="true"]):hover{color:var(--acc-hi)}
  .hn-seg .go{box-shadow:inset 1px 0 0 var(--line3)}
  .hn-game{position:relative;aspect-ratio:16/9;margin-top:10px;overflow:hidden;box-shadow:0 0 0 1px var(--line2);
    background:linear-gradient(180deg,#8d9399 0%,#646a72 30%,#3a3f45 52%,#25282c 53%,#1b1d20 100%)}
  .hn-game::before{content:"";position:absolute;left:0;right:0;top:12%;height:41%;opacity:.9;
    background:linear-gradient(90deg,#4b5057 0 9%,transparent 9% 12%,#3f444a 12% 22%,transparent 22% 25%,#555a61 25% 31%,transparent 31% 36%,#43484e 36% 52%,transparent 52% 56%,#4e535a 56% 66%,transparent 66% 70%,#3c4146 70% 84%,transparent 84% 87%,#50555c 87% 100%);
    clip-path:polygon(0 30%,9% 30%,9% 0,22% 0,22% 40%,31% 40%,31% 10%,52% 10%,52% 35%,66% 35%,66% 5%,84% 5%,84% 45%,100% 45%,100% 100%,0 100%)}
  .hn-game::after{content:"";position:absolute;inset:0;background:radial-gradient(120% 90% at 50% 40%,transparent 50%,rgba(0,0,0,.45) 100%)}
  .xh{position:absolute;z-index:2;left:50%;top:50%;width:4px;height:4px;margin:-2px;background:rgba(255,255,255,.85)}
  .cap{position:absolute;z-index:3;left:10px;bottom:8px;font:500 8.5px/1 var(--f-mono);letter-spacing:.1em;color:rgba(255,255,255,.5)}
  .hn-card{position:absolute;z-index:2;right:0;top:52%;width:48%;padding:10px 13px 13px 15px;background:rgba(0,0,0,.72);color:#fff}
  .hn-card b{display:block;font:400 14px/1.3 var(--f-zh);overflow-wrap:anywhere}
  .hn-card p{margin:5px 0 0;font:10.5px/1.6 var(--f-zh);color:#cdcdcd;white-space:pre-line;overflow-wrap:anywhere}
  .hn-card i{position:absolute;left:0;bottom:0;height:2px;width:62%;background:#e8e8e8}
  .hn-card i.run{animation:hnLife 3.5s linear forwards}
  @keyframes hnLife{from{width:100%}to{width:0}}
</style>
