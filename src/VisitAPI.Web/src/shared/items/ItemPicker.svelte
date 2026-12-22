<script>
  import { IP, IT, IPGROUPS, closeItems, itemsLoad, dragCard } from './items.svelte.js';
  import { tt } from '../../lib/i18n.js';
  import { ui } from '../../lib/prefs.svelte.js';

  let { page } = $props();
  const t = tt({
    zh:{ip_title:'选择物品', ip_all:'全部', ip_none:'没有匹配的物品', ip_foot:'显示 {0} / 共 {1} 件 · 数据来自 SPT_Data', ip_mods:'（含模组加的 {0} 件，读自各模组的 CustomItems）',
      ip_allcat:'＋ 整类加入「{0}」（{1} 件）', ip_loading:'读取物品表…', ip_search:'按名字或 id 搜'},
    en:{ip_title:'Pick an item', ip_all:'All', ip_none:'No matching item', ip_foot:'Showing {0} of {1} · from SPT_Data', ip_mods:' (incl. {0} added by mods, read from their CustomItems)',
      ip_allcat:'+ Add the whole “{0}” category ({1} items)', ip_loading:'Loading items…', ip_search:'Search name or id'}
  });
  const MODS = {id:'__mod', zh:'模组加的物品', en:'Items added by mods'};
  let card = $state(), inp = $state(), at = $state(null);
  const show = $derived(IP.open && IP.at === page);
  const D = $derived(IT.data);
  const nm = c => (IP.zh ? c.zh : c.en) || c.id.slice(0, 8);
  const num = n => Number(n || 0).toLocaleString(ui.lang === 'zh' ? 'zh-CN' : 'en-US');
  const groups = $derived(D ? [...IPGROUPS, ...(D.items.some(i => i.mod) ? [MODS] : [])] : []);
  const tops = $derived(D ? D.cats.filter(c => !c.parent && nm(c).trim()) : []);
  const kids = p => D.cats.filter(c => c.parent === p && nm(c).trim());
  const V = $derived.by(() => {
    if (!D) return null;
    const under = new Set([IP.cat]);
    for (let n = 0; n < 3; n++) D.cats.forEach(c => { if (under.has(c.parent)) under.add(c.id); });
    const grp = groups.find(g => g.id === IP.cat);
    const inCat = it => grp ? (grp.ids ? grp.ids.includes(it.id) : !!it.mod) : (!IP.cat || under.has(it.cat));
    const s = IP.q.trim().toLowerCase();
    const list = D.items.filter(it => inCat(it) && (!s || String(it.zh).toLowerCase().includes(s) || String(it.en).toLowerCase().includes(s) || it.id.includes(s))).slice(0, 400);
    const wn = grp || D.cats.find(c => c.id === IP.cat), whole = IP.all && wn ? D.items.filter(inCat) : [];
    return {list, wn, whole};
  });
  const nmod = $derived(D ? D.items.filter(i => i.mod).length : 0);
  $effect(() => { if (show){ itemsLoad(); queueMicrotask(() => inp?.focus()); } });

  function one(it){ const cb = IP.pick; closeItems(); cb?.(it); }
  function whole(){ const cb = IP.all, {whole:w, wn} = V; closeItems(); cb(w, wn); }
  const grab = e => dragCard(e, card, p => { at = p; });
</script>

<svelte:window onkeydown={e => { if (show && e.key === 'Escape') closeItems(); }} />
{#if show}
  <div class="ipk" bind:this={card} role="dialog" aria-label={IP.title || t('ip_title')} style:left={at ? at.x + 'px' : null} style:top={at ? at.y + 'px' : null}>
    <!-- svelte-ignore a11y_no_static_element_interactions -->
    <header class="ipk-hd" onpointerdown={grab}>
      <b><i></i>ITEMS</b><span>{IP.title || t('ip_title')}</span>
      <input bind:this={inp} bind:value={IP.q} placeholder={t('ip_search')} aria-label={t('ip_search')} spellcheck="false" />
      <button class="ipk-x" type="button" aria-label={t('close')} onclick={closeItems}><svg viewBox="0 0 11 11" aria-hidden="true"><path d="M1.5 1.5l8 8M9.5 1.5l-8 8"/></svg></button>
    </header>
    {#if !D}
      <p class="ipk-say" class:bad={IT.err}>{IT.err || t('ip_loading')}</p>
    {:else}
      <div class="ipk-body">
        <nav class="ipk-cats">
          <button type="button" data-c="" aria-pressed={IP.cat === ''} onclick={() => { IP.cat = ''; }}>{t('ip_all')}</button>
          {#each groups as g}<button type="button" class="grp" data-c={g.id} aria-pressed={IP.cat === g.id} onclick={() => { IP.cat = g.id; }}>{IP.zh ? g.zh : g.en}</button>{/each}
          {#each tops as c}
            <button type="button" data-c={c.id} aria-pressed={IP.cat === c.id} onclick={() => { IP.cat = c.id; }}>{nm(c)}</button>
            {#each kids(c.id) as k}<button type="button" class="sub" data-c={k.id} aria-pressed={IP.cat === k.id} onclick={() => { IP.cat = k.id; }}>{nm(k)}</button>{/each}
          {/each}
        </nav>
        <div class="ipk-list">
          {#each V.list as it (it.id)}
            <button class="ipk-row" type="button" data-i={it.id} onclick={() => one(it)}>
              <b class="pn">{IP.zh ? it.zh : it.en}</b><span class="pe">{IP.zh ? it.en : it.zh}{it.mod ? ' · ' + it.mod : ''}</span><em class="pp">₽ {num(it.price)}</em></button>
          {:else}<p class="ipk-say">{t('ip_none')}</p>{/each}
        </div>
      </div>
      <footer class="ipk-ft"><span>{t('ip_foot', V.list.length, D.items.length) + (nmod ? t('ip_mods', nmod) : '')}</span>
        {#if V.whole.length}<button class="ipk-all" type="button" onclick={whole}>{t('ip_allcat', nm(V.wn), V.whole.length)}</button>{/if}</footer>
    {/if}
  </div>
{/if}

<style>
  .ipk{position:absolute;z-index:30;right:48px;top:26px;width:min(820px,calc(100% - 32px));height:min(640px,calc(100% - 44px));display:grid;grid-template-rows:auto minmax(0,1fr) auto;
    background:var(--plate);box-shadow:0 0 0 1px var(--line3),0 30px 70px var(--sh)}
  :global(.motion) .ipk{animation:ipkIn .35s var(--ease) both}
  @keyframes ipkIn{from{opacity:0;transform:translateY(-8px)}}
  .ipk-hd{display:flex;align-items:center;gap:12px;height:46px;padding:0 6px 0 14px;background:var(--tag);color:var(--tag-ink);cursor:move;user-select:none;touch-action:none}
  .ipk-hd b{display:flex;align-items:center;gap:7px;font:700 9px/1 var(--f-mono);letter-spacing:.24em}
  .ipk-hd b i{width:7px;height:7px;background:var(--acc)}
  .ipk-hd span{font:600 13.5px/1 var(--f-zhs);letter-spacing:.14em;white-space:nowrap}
  .ipk-hd input{flex:1;min-width:80px;height:30px;padding:0 10px;background:var(--plate);border:0;color:var(--fg);font:12.5px/1 var(--f-ui);outline:none;cursor:text}
  .ipk-hd input:focus{box-shadow:inset 0 -2px 0 var(--acc)}
  .ipk-x{width:30px;height:30px;display:grid;place-items:center;opacity:.75}
  .ipk-x:hover{opacity:1}
  .ipk-x svg{width:11px;height:11px;stroke:currentColor;fill:none;stroke-width:1.4}
  .ipk-body{display:grid;grid-template-columns:214px minmax(0,1fr);min-height:0}
  .ipk-cats{overflow-y:auto;padding:8px 0;border-right:1px solid var(--line2);background:color-mix(in srgb,var(--nametag) 22%,var(--plate))}
  .ipk-cats button{display:block;width:100%;padding:6px 14px;text-align:left;font:12.5px/1.35 var(--f-zh);color:var(--fg2)}
  .ipk-cats button.sub{padding-left:28px;font-size:11.5px;color:var(--fg3)}
  .ipk-cats button.grp{font-weight:600;color:var(--fg)}
  .ipk-cats button:hover{color:var(--acc-hi)}
  .ipk-cats button[aria-pressed="true"]{background:var(--tag);color:var(--tag-ink)}
  .ipk-list{overflow-y:auto;padding:4px 0}
  .ipk-row{display:grid;grid-template-columns:minmax(0,1fr) minmax(0,.85fr) 96px;align-items:baseline;gap:12px;width:100%;padding:7px 16px;text-align:left;border-bottom:1px dashed var(--line)}
  .ipk-row:hover{background:var(--ink2);box-shadow:inset 3px 0 0 var(--acc)}
  .pn{font:600 12.5px/1.35 var(--f-zh);color:var(--fg);overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
  .pe{font:11px/1.35 var(--f-zh);color:var(--fg3);overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
  .pp{font:500 11px/1 var(--f-mono);font-style:normal;color:var(--fg2);text-align:right}
  .ipk-say{margin:0;padding:18px;font:12px/1.6 var(--f-zh);color:var(--fg3)}
  .ipk-say.bad{color:var(--bad)}
  .ipk-ft{display:flex;align-items:center;gap:12px;min-height:38px;padding:4px 8px 4px 16px;border-top:1px solid var(--line2);font:500 10px/1.4 var(--f-mono);color:var(--fg3)}
  .ipk-all{margin-left:auto;height:28px;padding:0 12px;background:var(--tag);color:var(--tag-ink);font:600 11.5px/1 var(--f-zh);white-space:nowrap}
  .ipk-all:hover{filter:brightness(1.15)}
  @media (max-width:860px){.ipk{left:8px!important;right:8px;width:auto}.ipk-body{grid-template-columns:140px minmax(0,1fr)}.ipk-row{grid-template-columns:minmax(0,1fr) 80px}.pe{display:none}}
</style>
