<script>
  import { hs } from './hint.svelte.js';
  import { tagsOf, onceTag, langsTag } from './words.js';
  import { t } from './copy.js';

  let { r, tilt = 0 } = $props();
  const h = $derived(r.b.hint), on = $derived(hs.sel === r.b._k), title = $derived(String(h.title || '').trim());
</script>

<button class="hn-slip" class:on type="button" data-slip={r.b._k} aria-current={on ? 'true' : undefined} style:--r="{[-1.3, 1, -.6][tilt]}deg" onclick={() => { hs.sel = r.b._k; }}>
  <i></i>
  <b class:none={!title}>{title || t('hnNoTitle')}</b>
  <span class="bd">{h.text}</span>
  <span class="cd">{#each tagsOf(hs.bd, h) as x}<span>{x}</span>{/each}</span>
  <span class="ft"><span>{onceTag(h)}</span>{#if hs.bd.files.length > 1}<span class="fl" title={r.file}>{r.file}</span>{/if}<span>{langsTag(h)}</span></span>
</button>

<style>
  .hn-slip{position:relative;flex:none;display:flex;flex-direction:column;width:204px;height:122px;margin:24px 0 12px;padding:14px 13px 8px;text-align:left;background:var(--plate);
    box-shadow:0 0 0 1px var(--line2),0 12px 22px -14px var(--sh);transform:rotate(var(--r,0deg));transform-origin:50% -8px;transition:transform .25s var(--ease),box-shadow .25s}
  .hn-slip:hover{transform:rotate(0deg) translateY(-2px)}
  .hn-slip.on{box-shadow:0 0 0 2px var(--acc),0 18px 30px -14px rgba(var(--acc-rgb),.5)}
  i{position:absolute;left:50%;top:-15px;width:12px;height:26px;margin-left:-6px;background:var(--strap)}
  i::after{content:"";position:absolute;left:5px;top:4px;width:2px;height:18px;background:var(--slate)}
  .on i{background:var(--acc)}
  .on i::after{background:rgba(255,255,255,.6)}
  b{flex:none;font:600 14px/1.3 var(--f-zhs);letter-spacing:.06em;color:var(--fg);white-space:nowrap;overflow:hidden;text-overflow:ellipsis}
  b.none{font-weight:500;color:var(--fg3)}
  .bd{display:-webkit-box;margin-top:5px;font:11.5px/1.55 var(--f-zh);color:var(--fg2);-webkit-line-clamp:2;line-clamp:2;-webkit-box-orient:vertical;overflow:hidden}
  .cd{display:flex;gap:4px;margin-top:auto;overflow:hidden}
  .cd span{flex:0 1 auto;min-width:24px;padding:3px 5px;box-shadow:inset 0 0 0 1px var(--line3);font:500 9.5px/1.1 var(--f-mono);color:var(--fg2);white-space:nowrap;overflow:hidden;text-overflow:ellipsis}
  .ft{display:flex;justify-content:space-between;gap:8px;margin-top:7px;padding-top:6px;border-top:1px dashed var(--line3);font:600 8.5px/1 var(--f-mono);letter-spacing:.1em;color:var(--fg3);white-space:nowrap}
  .ft .fl{min-width:0;letter-spacing:0;overflow:hidden;text-overflow:ellipsis}
</style>
