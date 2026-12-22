<script>
  import { tick } from 'svelte';
  import { PK, rowsOf, rowWhat, barOf, pickRow, askText, askSave, askDrop, askNo, formOpen, formNo, formGo, elsewhere, closeCard } from './pack.svelte.js';
  import { pt } from './copy.js';

  let { kind } = $props();
  let el = $state(), inp = $state();
  const P = $derived(kind === 'pack');
  const rows = $derived(rowsOf(kind));
  const bar = $derived(barOf(kind));
  $effect(() => {
    if (!el) return;
    const win = el.closest('.win')?.getBoundingClientRect(), r = el.parentElement.getBoundingClientRect();
    const over = r.left + el.offsetWidth - ((win ? win.right : innerWidth) - 30);
    el.style.left = (over > 0 ? -Math.min(over, r.left - 8) : 0) + 'px';
  });
  $effect(() => { if (PK.form && inp) tick().then(() => inp?.focus()); });
  const key = e => { if (e.key === 'Enter'){ e.preventDefault(); formGo(); } };
  const isTo = r => !!PK.ask && !PK.ask.to.create && PK.ask.to.path === r.path;
</script>

<svelte:window onkeydown={e => { if (e.key === 'Escape') closeCard(); }} />
<aside class="libsheet" bind:this={el} data-card={kind} aria-label={pt(P ? 'pk_title' : 'ml_title')}>
  <div class="sh-hd"><span class="k">{P ? 'PACK' : 'MODLIB'}</span><b>{pt(P ? 'pk_title' : 'ml_title')}</b><span class="sub">{pt(P ? 'pk_sub' : 'ml_sub')}</span>
    <button class="sh-x" type="button" aria-label={pt('close')} onclick={closeCard}><svg viewBox="0 0 11 11" aria-hidden="true"><path d="M1.5 1.5l8 8M9.5 1.5l-8 8"/></svg></button></div>
  <div class="sh-body">
    {#if bar.short}<div class="pathbar" title={bar.full}>{bar.short}</div>
    {:else if P && PK.pack}<p class="lnote">{pt('pk_nodir')}</p>{/if}
    {#if PK.bad[kind]}<p class="lbad" data-err="load">{pt('pk_load_bad', PK.bad[kind])}</p>{/if}
    <div class="llist">
      {#each rows as r (r.path)}
        <button class="lrow" class:on={r.cur} class:to={isTo(r)} type="button" title={r.path} data-row={r.name} disabled={PK.busy && !r.cur} onclick={() => pickRow(kind, r)}>
          <i class="dot"></i><span>{r.name}</span>{#if r.cur}<b class="now">{pt('pk_cur')}</b>{/if}{#if isTo(r)}<b class="goto">{pt('pk_goto')}</b>{/if}<em>{rowWhat(kind, r)}</em></button>
      {/each}
    </div>
    {#if P && PK.pack?.dir}
      {#if PK.form}
        <div class="lform">
          <label for="pkNew">{pt('pk_f_name')}</label>
          <input id="pkNew" class="inp" bind:this={inp} bind:value={PK.form.name} onkeydown={key} spellcheck="false" autocomplete="off" />
          {#if PK.form.err}<p class="lbad" data-err="form">{PK.form.err}</p>{/if}
          <div class="row">
            <button class="pbtn ink" type="button" data-act="make" disabled={PK.busy} onclick={formGo}>{pt('pk_f_go')}</button>
            <button class="pbtn" type="button" data-act="nomake" onclick={formNo}>{pt('pk_f_no')}</button>
          </div>
          <p>{pt('pk_f_note')}</p>
        </div>
      {:else}
        <button class="dash" type="button" data-act="new" onclick={formOpen}>{pt('pk_new')}<em>{pt('pk_new_d')}</em></button>
      {/if}
    {/if}
    {#if PK.ask}
      <div class="lask">{@html askText(PK.ask)}
        <div class="row">
          <button class="pbtn ink" type="button" data-act="save" disabled={PK.busy} onclick={askSave}>{pt('pk_ask_save')}</button>
          <button class="pbtn" type="button" data-act="drop" disabled={PK.busy} onclick={askDrop}>{pt('pk_ask_drop')}</button>
          <button class="pbtn" type="button" data-act="stay" disabled={PK.busy} onclick={askNo}>{pt('pk_ask_no')}</button>
        </div>
      </div>
    {/if}
    {#if PK.err}<p class="lbad" data-err="card">{@html PK.err}</p>{/if}
    <div class="other">{pt(P ? 'pk_other' : 'ml_other')}<button class="lk" type="button" data-act="else" onclick={() => elsewhere(kind)}>{pt('pk_else')}</button>{#if !P}<span>{pt('ml_else_d')}</span>{/if}</div>
    <p class="sh-note">{@html pt(P ? 'pk_note' : 'ml_note')}</p>
  </div>
</aside>

<style>
  .libsheet{position:absolute;z-index:30;top:calc(100% + 18px);left:0;width:440px;max-width:calc(100vw - 24px);max-height:calc(100vh - 140px);display:grid;
    grid-template-rows:auto minmax(0,1fr);background:var(--plate);box-shadow:0 0 0 1px var(--line2),0 26px 60px var(--sh);color:var(--fg);text-align:left;
    white-space:normal;user-select:text;-webkit-app-region:no-drag;app-region:no-drag}
  :global(.motion) .libsheet{animation:lsIn .35s var(--ease) both}
  @keyframes lsIn{from{opacity:0;transform:translateY(-8px)}}
  .sh-hd{display:flex;align-items:center;gap:10px;height:32px;padding-right:4px;background:var(--tag);color:var(--tag-ink);min-width:0}
  .sh-hd .k{align-self:stretch;display:flex;align-items:center;padding:0 10px;background:var(--acc-fill);color:var(--acc-ink);font:700 8.5px/1 var(--f-mono);letter-spacing:.22em}
  .sh-hd b{font:700 13px/1 var(--f-zh);letter-spacing:.08em;white-space:nowrap}
  .sh-hd .sub{flex:1;min-width:0;font:500 11px/1 var(--f-zh);opacity:.65;white-space:nowrap;overflow:hidden;text-overflow:ellipsis}
  .sh-x{width:28px;height:28px;display:grid;place-items:center;opacity:.75}
  .sh-x:hover{opacity:1}
  .sh-x svg{width:11px;height:11px;stroke:currentColor;fill:none;stroke-width:1.4}
  .sh-body{overflow-y:auto;padding:12px 14px 14px}
  .pathbar{padding:7px 9px;background:var(--ink2);font:500 11px/1.3 var(--f-mono);color:var(--fg2);word-break:break-all}
  .lnote{margin:0;font:12px/1.55 var(--f-zh);color:var(--fg3)}
  .llist{display:grid;gap:4px;margin-top:8px}
  .lrow{display:flex;align-items:center;gap:9px;width:100%;min-height:38px;padding:6px 10px;text-align:left;background:var(--paper);box-shadow:0 0 0 1px var(--line2);
    font:500 12.5px/1.3 var(--f-mono);color:var(--fg);transition:box-shadow .2s}
  .lrow:hover:not(:disabled){box-shadow:0 0 0 1px var(--acc)}
  .lrow:disabled{opacity:.6}
  .lrow.on{box-shadow:0 0 0 2px var(--acc);cursor:default;opacity:1}
  .lrow.to{box-shadow:0 0 0 2px var(--warn);background:color-mix(in srgb,var(--warn) 6%,var(--paper))}
  .dot{flex:none;width:9px;height:9px;border-radius:50%;box-shadow:inset 0 0 0 1.5px var(--line3)}
  .lrow.on .dot{background:var(--acc);box-shadow:none}
  .lrow.to .dot{background:var(--warn);box-shadow:none}
  .lrow span{min-width:0;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
  .now,.goto{flex:none;padding:2px 5px;font:700 9px/1 var(--f-zh)}
  .now{background:var(--acc-fill);color:var(--acc-ink)}
  .goto{background:var(--warn);color:#fff}
  .lrow em{margin-left:auto;flex:none;font:500 10.5px/1 var(--f-zh);font-style:normal;color:var(--fg3)}
  .dash{display:flex;align-items:center;gap:9px;width:100%;min-height:38px;margin-top:10px;padding:6px 10px;text-align:left;border:1px dashed var(--line3);
    font:600 12.5px/1.3 var(--f-zh);color:var(--fg2);transition:color .2s,border-color .2s}
  .dash:hover{color:var(--acc-hi);border-color:var(--acc)}
  .dash em{margin-left:auto;flex:none;font:500 10px/1 var(--f-mono);font-style:normal;letter-spacing:.04em;color:var(--fg3)}
  .lform{margin-top:10px;padding:11px 12px 12px;border:1px solid var(--acc);background:color-mix(in srgb,var(--acc) 4%,var(--plate))}
  .lform label{display:block;margin-bottom:6px;font:700 11.5px/1.3 var(--f-zh);color:var(--fg)}
  .lform .inp{display:block;width:100%;height:32px;padding:0 9px;border:0;box-shadow:inset 0 0 0 1px var(--line3);background:#fff;font:500 13px/1 var(--f-mono);color:#21273a;outline:0}
  .lform .inp:focus{box-shadow:inset 0 0 0 2px var(--acc)}
  .lform>p{margin:9px 0 0;font:11px/1.6 var(--f-zh);color:var(--fg3)}
  .row{display:flex;flex-wrap:wrap;gap:8px;margin-top:10px}
  .row .pbtn{height:30px;padding:0 12px;font-size:12px;letter-spacing:.06em}
  .lask{margin:10px 0 0;padding:9px 11px;border-left:2px solid var(--warn);background:color-mix(in srgb,var(--warn) 9%,transparent);font:12px/1.6 var(--f-zh);color:var(--fg)}
  .lask .row{margin-top:9px}
  .lbad{margin:8px 0 0;font:12px/1.55 var(--f-zh);color:var(--bad);word-break:break-all}
  .other{display:flex;flex-wrap:wrap;align-items:baseline;gap:0 8px;margin-top:10px;font:12px/1.5 var(--f-zh);color:var(--fg3)}
  .lk{color:var(--acc-hi);font:700 12px/1.5 var(--f-zh);border-bottom:1px solid currentColor}
  .sh-note{margin:12px 0 0;padding-top:10px;border-top:1px solid var(--line);font:11.5px/1.65 var(--f-zh);color:var(--fg3)}
  .sh-note :global(b){color:var(--fg2)}
</style>
