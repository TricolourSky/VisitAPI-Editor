<script>
  import { Q, touch, dig, put, del, KPARTS, botGroups, itemLabel, effectiveZone, rolesLoad } from '../../shared/quest/index.js';
  import { itemsLoad } from '../../shared/items/items.svelte.js';
  import { closeMenu, ui } from './menu.svelte.js';
  import { t } from './copy.js';

  let { rows } = $props();
  const F = $derived.by(() => { Q.rev; return rows.flatMap(([o, fs]) => fs.map(([f, kind, key]) => ({o, f, kind, key, v:dig(o, f)}))); });
  $effect(() => { if (F.some(x => x.kind === 'roles')) rolesLoad(); if (F.some(x => x.kind === 'items' && x.v?.length)) itemsLoad(); });
  const arr = x => Array.isArray(x.v) ? x.v : [];
  const keep = (x, cur) => { if (cur.length) put(x.o, x.f, cur); else del(x.o, x.f); touch(); };
  const chip = (x, val) => keep(x, arr(x).includes(val) ? arr(x).filter(v => v !== val) : [...arr(x), val]);
  const grp = (x, g) => { const on = g.roles.every(r => arr(x).includes(r)), cur = arr(x).filter(r => !g.roles.includes(r)); keep(x, on ? cur : [...cur, ...g.roles]); };
  const addItem = x => ui(null).pick({one:it => { const cur = arr(x).slice(); if (!cur.includes(it.id)) cur.push(it.id); keep(x, cur); }});
  const zones = type => { const m = new Map(); (Q.db?.zones || []).filter(z => z.type === type).forEach(z => m.set(z.id, m.get(z.id)?.length === 0 || !z.locations.length ? [] : [...new Set([...(m.get(z.id) || []), ...z.locations])])); return [...m]; };
  const ztype = o => o.conditionType === 'VisitPlace' ? 'visit' : 'placeitem';
  function setv(x, e){
    const i = e.currentTarget, v = i.value.trim();
    if (x.kind === 'zone' && x.f === 'target' && !v){ i.setCustomValidity(t('q_zone_input')); i.reportValidity(); return; }
    i.setCustomValidity('');
    if (!v) del(x.o, x.f); else put(x.o, x.f, x.kind === 'num' ? (Number.isFinite(+v) ? +v : 0) : v);
    touch();
  }
</script>

<div class="adv" role="group" aria-label={t('q_m_adv')}>
  <b class="adv-t">{t('q_m_adv')}</b>
  {#each F as x}
    {#if x.kind === 'parts' || x.kind === 'roles'}
      {@const opts = x.kind === 'parts' ? KPARTS : Q.roles || []}
      {@const gs = x.kind === 'roles' ? botGroups() : []}
      {#if (x.kind === 'parts' || Q.roles) && (opts.length || gs.length)}
        <div class="advrow tall"><i>{t(x.key)}</i><div class="chips">
          {#each gs as g}<button type="button" class="g" data-kgrp={x.f} aria-pressed={g.roles.every(r => arr(x).includes(r))} onclick={() => grp(x, g)}>{t(g.boss ? 'q_adv_boss' : 'q_adv_grp', g.name)}</button>{/each}
          {#each opts as o}<button type="button" data-t={x.f} data-o={o} aria-pressed={arr(x).includes(o)} onclick={() => chip(x, o)}>{o}</button>{/each}
        </div></div>
      {/if}
    {:else if x.kind === 'items'}
      <div class="advrow tall"><i>{t(x.key)}</i><div class="chips">
        {#each arr(x) as id, ix}<button type="button" data-x={x.f} title={id} onclick={() => keep(x, arr(x).filter((_, k) => k !== ix))}>{itemLabel(id)} ✕</button>{/each}
        <button type="button" class="add" data-add={x.f} onclick={() => addItem(x)}>＋ {t('q_adv_add')}</button>
      </div></div>
    {:else}
      <label class="advrow"><i>{t(x.key)}</i>
        {#if x.kind === 'zone'}
          <input data-v={x.f} data-zone="1" list="qzones-{ztype(x.o)}" value={x.v ?? ''} spellcheck="false" onchange={e => setv(x, e)}
            placeholder={!x.v && x.f === 'zoneId' && effectiveZone(x.o) ? t('q_zone_inherit', effectiveZone(x.o)) : t('q_zone_input')} />
          <datalist id="qzones-{ztype(x.o)}">{#each zones(ztype(x.o)) as [id, locs]}<option value={id}>{locs.length ? locs.join(' / ') : t('q_map_any')}</option>{/each}</datalist>
        {:else if x.kind === 'bool'}
          <button type="button" class="sw" data-b={x.f} aria-pressed={!!x.v} onclick={() => { put(x.o, x.f, !x.v); touch(); }}>{t(x.v ? 'q_adv_yes' : 'q_adv_no')}</button>
        {:else if x.kind === 'cmp'}
          <button type="button" class="sw" data-c={x.f} onclick={() => { put(x.o, x.f, x.v === '<=' ? '>=' : '<='); touch(); }}>{x.v || '>='}</button>
        {:else}
          <input data-v={x.f} data-n={x.kind === 'num' ? 1 : 0} type={x.kind === 'num' ? 'number' : 'text'} value={x.v ?? ''} onchange={e => setv(x, e)} />
        {/if}
      </label>
    {/if}
  {/each}
  <p class="adv-n">{t('q_adv_note')}</p>
  <button class="adv-x" type="button" aria-label={t('close')} onclick={closeMenu}>×</button>
</div>

<style>
  .adv{position:relative;display:grid;gap:6px;margin:8px 0 4px;padding:10px 36px 10px 12px;background:var(--ink2);box-shadow:inset 3px 0 0 var(--acc)}
  .adv-t{font:700 9px/1 var(--f-mono);letter-spacing:.22em;color:var(--fg2);text-transform:uppercase}
  .advrow{display:grid;grid-template-columns:minmax(120px,190px) minmax(0,1fr);align-items:center;gap:10px;font:12px/1.4 var(--f-zh);color:var(--fg)}
  .advrow.tall{align-items:start}
  .advrow i{font-style:normal;color:var(--fg2)}
  .advrow input{height:28px;padding:0 8px;background:var(--plate);border:1px solid var(--line2);font:12px/1 var(--f-mono);color:var(--fg);outline:none;max-width:280px}
  .advrow input:focus{border-color:var(--acc)}
  .advrow input:invalid{border-color:var(--bad)}
  .sw,.chips button{justify-self:start;height:26px;padding:0 9px;background:var(--plate);box-shadow:inset 0 0 0 1px var(--line2);font:600 11.5px/1 var(--f-zh);color:var(--fg)}
  .sw[aria-pressed="true"],.chips button[aria-pressed="true"]{background:var(--tag);color:var(--tag-ink);box-shadow:none}
  .sw:hover,.chips button:hover{color:var(--acc-hi);box-shadow:inset 0 0 0 1px var(--acc)}
  .chips{display:flex;flex-wrap:wrap;gap:4px}
  .chips button{font:500 11px/1 var(--f-mono)}
  .chips button.g{font:700 11.5px/1 var(--f-zh)}
  .chips button.add{font:600 11.5px/1 var(--f-zh);box-shadow:inset 0 0 0 1px var(--fg3);background:none}
  .adv-n{margin:4px 0 0;font:11px/1.5 var(--f-zh);color:var(--fg3)}
  .adv-x{position:absolute;right:6px;top:6px;width:24px;height:24px;font:400 16px/1 var(--f-ui);color:var(--fg3)}
  .adv-x:hover{color:var(--bad)}
</style>
