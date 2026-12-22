<script>
  import Sign from './Sign.svelte';
  import Rack from './Rack.svelte';
  import { acts } from '../../lib/shell.svelte.js';
  import { readEnv, rootsOf } from '../about/env.js';
  import { RACKS, liveDir } from './restore.js';
  import { t } from './copy.js';

  let { hidden } = $props();
  let bk = $state(null), err = $state(''), roots = $state.raw({});
  const sw = $state({});
  async function load(){
    const env = await readEnv();
    if (env.bkErr){ err = env.bkErr.message; return; }
    roots = rootsOf(env); bk = env.bk; err = '';
  }
  $effect(() => { if (!hidden) load(); });
  function tail(dir, area){
    const s = (dir || '').split(/[\\/]/).filter(Boolean), i = area === 'dlg' ? -1 : s.findLastIndex(x => x.toLowerCase() === 'db');
    return s.slice(i > 0 ? i - 1 : -3).join('\\');
  }
  const racks = $derived.by(() => {
    if (!bk) return [];
    let n = 0;
    const tickets = a => { const full = liveDir(a, roots) || '';
      return (bk.areas?.[a] || []).map(e => ({...e, area:a, no:++n, full, dir:tail(full, a)})); };
    return RACKS.map(r => ({...r, off:!bk.roots?.[r.root], list:r.areas.flatMap(tickets)}));
  });
  const all = $derived(racks.flatMap(r => r.list));
  async function done(e, d){
    const key = e.area + '|' + e.name, was = sw[key] === e.stamp;
    await load();
    const now = bk?.areas?.[e.area]?.find(x => x.name === e.name);
    if (d && !d.revived && now){ if (was) delete sw[key]; else sw[key] = now.stamp; }
  }
  acts.back = {foot:() => bk ? t('ckFoot', all.length, all.filter(e => !e.live).length) : ''};
</script>

<section class="page pbk" {hidden} aria-label={t('nav_back')}>
  <Sign ready={!!bk} />
  {#if err}<p class="ck-err">{t('ckLoadFail', err)}</p>{/if}
  <div class="ck-racks" data-tour={bk ? 'k_secs' : null}>
    {#each racks as r (r.k)}<Rack rack={r} {sw} ondone={done} />{/each}
  </div>
</section>

<style>
  .pbk{padding:24px 52px 40px}
  .ck-err{margin:24px 0 0;padding:7px 10px;border-left:2px solid var(--bad);background:color-mix(in srgb,var(--bad) 8%,transparent);font:12.5px/1.6 var(--f-zh);color:var(--bad)}
  .ck-racks{display:grid;grid-template-columns:repeat(4,minmax(0,1fr));gap:22px;margin-top:30px}
  @media (max-width:1500px){.ck-racks{grid-template-columns:repeat(2,minmax(0,1fr))}}
  @media (max-width:900px){.ck-racks{grid-template-columns:minmax(0,1fr)}}
  @media (max-width:860px){.pbk{padding:18px 12px 30px}}
</style>
