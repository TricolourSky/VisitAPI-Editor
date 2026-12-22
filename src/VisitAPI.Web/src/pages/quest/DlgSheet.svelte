<script>
  import { Q, linksFor, trigsFor, trigAct, nativeFor, LINK_GROUPS, linksLoad, linkApply } from '../../shared/quest/index.js';
  import { toast } from '../../lib/shell.svelte.js';
  import { buildNow } from '../../lib/build.svelte.js';
  import { M, menu, closeMenu, toggle } from './menu.svelte.js';
  import { goNode, dlgSync } from './page.svelte.js';
  import Sec from './Sec.svelte';
  import Menu from './Menu.svelte';
  import Hint from './Hint.svelte';
  import { t } from './copy.js';

  $effect(() => { if (!Q.links) linksLoad(); });
  const L = $derived(Q.links);
  const V = $derived(L?.ok ? {links:linksFor(Q.cur), trigs:trigsFor(Q.cur), native:nativeFor(Q.cur)} : null);
  async function apply(file, node, opt, action, add){
    const why = await linkApply(file, node, opt, action, Q.cur, add);
    if (why) toast(why, 'bad'); else { dlgSync(file); buildNow(); }
  }
  function addLink(at, want){
    const all = (L.nodes || []).flatMap(f => f.nodes.map(n => ({f:f.file, n})));
    menu(at, t('q_m_node'), all.map((x, i) => ({a:String(i), n:'<' + x.n.name + '> · ' + t('q_nopts', x.n.opts.length)})), null, i => {
      const x = all[+i];
      menu(at, t('q_m_opt', x.n.name), x.n.opts.map((o, j) => ({a:String(j),
        n:(o.text || t('q_notext')).slice(0, 44) + (o.acts.length ? '  [' + t('q_opt_taken', o.acts.map(a => t('q_act_' + a)).join('/')) + ']' : '')})), null, j => {
        const done = act => { closeMenu(); apply(x.f, x.n.name, +j, act, true); };
        if (want !== 'complete') return done(want);
        menu(at, t('q_m_handover'), [{a:'complete', n:t('q_act_complete')}, {a:'handover', n:t('q_act_handover')}], null, done);
      });
    });
  }
  const unlink = (at, l) => toggle(at, () => menu(at, t('q_m_row'), [{a:'del', n:t('q_a_unlink')}], null, () => { closeMenu(); apply(l.file, l.node, l.opt, l.action, false); }));
</script>

{#if !L}<p class="wo-none top">{t('q_load')}</p>
{:else if !L.ok}<p class="wo-none top">{t('q_link_nows')}</p>
{:else}
  <p class="note">{@html t('q_link_note')}</p>
  {#each LINK_GROUPS as g}
    {@const rows = V.links.filter(l => g.acts.includes(l.action))}
    <Sec title={t(g.n)} code={g.code} count={rows.length} at={'link:' + g.acts[0]} addT={t('q_add_link')} add={L.canAttach ? () => toggle('link:' + g.acts[0], () => addLink('link:' + g.acts[0], g.acts[0])) : null}>
      <p class="hint">{t(g.tip)}</p>
      {#each rows as l, i}
        {@const at = 'unlink:' + g.acts[0] + ':' + i}
        <div class="wo-ref">
          <button class="go" type="button" data-goto="{l.file}|{l.node}" title={t('q_goto_dlg')} onclick={() => goNode(l.file, l.node)}><code>&lt;{l.node}&gt; #{l.opt + 1}</code><span>「{l.text || t('q_notext')}」</span></button>
          <em>{t('q_act_' + l.action)}</em>
          <button class="dots" type="button" data-unlink="{l.file}|{l.node}|{l.opt}|{l.action}" aria-label={t('q_m_row')} aria-expanded={M.at === at} onclick={() => unlink(at, l)}>⋮</button>
        </div>
        <Menu {at} />
      {:else}<p class="wo-none">{t('q_e_link')}</p>{/each}
    </Sec>
  {/each}
  <Sec title={t('q_sec_trig')} code="TRIGGERS" count={V.trigs.length}>
    <p class="hint">{t('q_hint_trig')}</p>
    {#each V.trigs as g}
      <div class="wo-ref trig"><span class="k">{g.kind}</span><span>{g.place} → <b>&lt;{g.node}&gt;</b> <i>{trigAct(g, Q.cur)}</i></span></div>
    {:else}<p class="wo-none">{t('q_e_trig')}</p>{/each}
  </Sec>
  {#if V.native.length}
    <Sec title={t('q_native_links')} code="NATIVE" count={V.native.length}>
      <p class="hint"><Hint k="q_native_links" /></p>
      {#each V.native as l}
        <div class="wo-ref trig"><span class="k">{t(l.action === 'AcceptQuest' ? 'q_act_accept' : 'q_act_complete')}</span><span>{l.file} <i>{l.element} / {l.line}</i></span></div>
      {/each}
    </Sec>
  {/if}
{/if}

<style>
  .note{margin:12px 14px 0;padding:10px 12px;border-left:2px solid var(--acc);background:color-mix(in srgb,var(--acc) 6%,transparent);font:12.5px/1.75 var(--f-zh);color:var(--fg2)}
  .wo-none.top{margin:12px 14px 0}
  .hint{margin:-4px 0 6px;font:12px/1.55 var(--f-zh);color:var(--fg3)}
  .wo-ref{position:relative;display:grid;grid-template-columns:minmax(0,1fr) auto auto;align-items:center;gap:12px;margin:0 0 2px;padding:8px 11px 8px 14px;background:var(--p2);box-shadow:inset 0 0 0 1px var(--line)}
  .wo-ref::before{content:"";position:absolute;left:0;top:0;bottom:0;width:3px;background:var(--stitch)}
  .wo-ref:hover{background:var(--ink2)}
  .go{display:flex;align-items:baseline;gap:12px;min-width:0;text-align:left}
  .go code{flex:none;font:600 11px/1 var(--f-mono);color:var(--fg)}
  .go span{min-width:0;font:12.5px/1.5 var(--f-zh);color:var(--fg2);overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
  .go:hover code,.go:hover span{color:var(--acc-hi)}
  .wo-ref em{font:600 10.5px/1 var(--f-zh);font-style:normal;padding:3px 7px;background:var(--ink2);color:var(--fg)}
  .wo-ref.trig{grid-template-columns:auto minmax(0,1fr)}
  .wo-ref.trig span:not(.k){font:12.5px/1.5 var(--f-zh);color:var(--fg2)}
  .wo-ref.trig b{font:600 11px/1 var(--f-mono);color:var(--fg)}
  .wo-ref.trig i{margin-left:6px;font-style:normal;color:var(--fg3)}
  .k{justify-self:start;padding:3px 6px;box-shadow:inset 0 0 0 1px var(--fg2);font:700 8.5px/1 var(--f-mono);letter-spacing:.12em;color:var(--fg)}
  .dots{width:24px;height:24px;font:700 14px/1 var(--f-ui);color:var(--fg2)}
  .dots:hover,.dots[aria-expanded="true"]{color:var(--acc-hi);background:var(--ink2)}
</style>
