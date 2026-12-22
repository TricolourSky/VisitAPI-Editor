<script>
  import { as, hbUrl, iconOf, isBox, itemOf, nameOf } from './assort.svelte.js';
  import { fill } from './edit.js';
  import { flat, kids, money, priceOf, short, symOf } from './rules.js';
  import { t } from './copy.js';

  let { p } = $props();
  const it = $derived(itemOf(p.id)), sc = $derived(as.sc);
  const pr = $derived(priceOf(sc, p.id)), fl = $derived(flat(sc, p.id)), ks = $derived(kids(sc, p.id));
  const empty = $derived(!!it && isBox(it._tpl) && !ks.length);
  const inf = $derived(!!it?.upd?.UnlimitedCount), n = $derived(it?.upd?.StackObjectsCount ?? 0), icon = $derived(it ? iconOf(it._tpl) : '');
  const tip = $derived(it ? [nameOf(it._tpl), p.w + '×' + p.h, fl ? symOf(pr._tpl) + money(pr.count) : 'BARTER',
    ks.length ? t('asHolds', nameOf(ks[0]._tpl), ks[0].upd?.StackObjectsCount ?? 1) : '', empty ? '⚠ ' + t('asEmptyT') : ''].filter(Boolean).join('　') : '');
</script>

{#if it}
  <div class="as-pos" class:w1={p.w === 1} style:left="calc(var(--c) * {p.x} + 1px)" style:top="calc(var(--c) * {p.y} + 1px)" style:width="calc(var(--c) * {p.w})" style:height="calc(var(--c) * {p.h})">
    <button class="as-item" class:on={as.sel === p.id} class:dim={as.only && p.ll !== as.only} class:empty type="button" data-it={p.id} title={tip} onclick={() => { as.sel = p.id; }}>
      <span class="nm">{nameOf(it._tpl)}</span>
      <span class="gl">{#if icon && !as.icoBad[icon]}<img src={hbUrl(icon)} alt="" loading="lazy" onerror={() => { as.icoBad[icon] = true; }} />
        {:else}<svg viewBox="0 0 40 36" aria-hidden="true"><path d="M4 8h32v24H4zM14 8V4h12v4M4 16h32M18 16v4h4v-4"/></svg>{/if}</span>
      <span class="ll" class:bad={p.ll > 4}>{p.ll}</span>
      {#if it.upd?.BuyRestrictionMax > 0}<i class="lim"></i>{/if}
      <span class="lab" class:bt={!fl}>{#if fl}<b>{short(pr.count)}</b>{symOf(pr._tpl)}{:else}<b>BARTER</b>{/if}<small class:few={!inf && n <= 3}>{inf ? '∞' : n}</small></span>
    </button>
    {#if empty}<button class="as-bang" type="button" title={t('asFill')} aria-label={t('asFill')} onclick={() => fill(p.id)}>!</button>{/if}
  </div>
{/if}

<style>
  .as-pos{position:absolute;padding:3px;transition:transform .25s var(--ease)}
  .as-pos:hover{transform:translateY(-2px);z-index:2}
  .as-item{position:relative;width:100%;height:100%;display:flex;flex-direction:column;background:var(--plate);text-align:left;box-shadow:0 0 0 1px var(--line2),0 6px 14px var(--sh);overflow:hidden;transition:box-shadow .2s,opacity .2s}
  .as-item.on{box-shadow:0 0 0 2px var(--acc),0 10px 22px var(--sh)}
  .as-item.empty{box-shadow:0 0 0 2px var(--warn),0 6px 14px var(--sh)}
  .as-item.on.empty{box-shadow:0 0 0 2px var(--acc),0 0 0 4px var(--warn),0 10px 22px var(--sh)}
  .as-item.dim{opacity:.32}
  .nm{position:absolute;left:5px;top:4px;right:14px;font:600 8px/1.15 var(--f-mono);color:var(--fg2);white-space:nowrap;overflow:hidden;text-overflow:ellipsis}
  .gl{flex:1;min-height:0;display:grid;place-items:center;padding-top:10px;color:var(--fg3)}
  .gl img{max-width:min(70%,64px);max-height:min(70%,56px);object-fit:contain;filter:brightness(0);opacity:.62}
  .gl svg{width:min(60%,40px);height:min(60%,36px);fill:none;stroke:currentColor;stroke-width:1.4}
  .ll{position:absolute;left:4px;bottom:22px;display:grid;place-items:center;width:15px;height:15px;background:var(--acc-fill);color:var(--acc-ink);font:700 8px/1 var(--f-mono)}
  .ll.bad{background:var(--bad)}
  .lim{position:absolute;right:4px;top:4px;width:7px;height:7px;border-radius:50%;background:var(--warn)}
  .lab{flex:none;display:flex;align-items:baseline;gap:3px;min-width:0;padding:3px 5px 4px;background:var(--tag);color:var(--tag-ink);font:600 9px/1 var(--f-mono)}
  .lab b{min-width:0;overflow:hidden;text-overflow:ellipsis;white-space:nowrap;font:400 clamp(9px,calc(var(--c) * .19),13px)/1 var(--f-serif)}
  .lab.bt b{font:700 9px/1 var(--f-mono);letter-spacing:.08em}
  .lab small{margin-left:auto;flex:none;font:600 7.5px/1 var(--f-mono);opacity:.75}
  .lab small.few{color:var(--warn);opacity:1}
  .as-bang{position:absolute;right:6px;bottom:25px;z-index:1;display:grid;place-items:center;width:16px;height:16px;background:var(--warn);color:#fff;font:700 10px/1 var(--f-ui)}
  .as-bang:hover{filter:brightness(1.12)}
  :global(.as-wb.small) .nm{display:none}
  :global(.as-wb.small) .gl{padding-top:2px}
  :global(.as-wb.small) .ll{bottom:20px;width:13px;height:13px}
  :global(.as-wb.small) .w1 .lab small{display:none}
</style>
