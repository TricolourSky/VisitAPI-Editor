<script>
  let { cap, title, tag, children } = $props();
</script>

<div class="wo-form">
  <div class="wo-sheet1">
    <div class="hd"><div class="no"><small>{cap}</small><b>{title}</b></div><span class="tag">{tag}</span></div>
    {@render children()}
  </div>
</div>

<style>
  .wo-form{grid-column:1/-1;min-height:0;overflow:auto;padding:28px 40px 40px}
  .wo-sheet1{max-width:980px;margin:0 auto;padding:22px 30px 26px 90px;background:var(--plate);box-shadow:0 0 0 1px var(--line3),8px 8px 0 color-mix(in srgb,var(--nametag) 70%,transparent),0 24px 50px var(--sh);
    background-image:radial-gradient(circle at 30px 14px,var(--paper) 6px,color-mix(in srgb,var(--line3) 80%,transparent) 6.5px,transparent 7.5px),linear-gradient(90deg,transparent 63px,color-mix(in srgb,var(--bad) 30%,transparent) 63px 64px,transparent 64px);
    background-size:64px 220px,100% 100%;background-repeat:repeat-y,no-repeat;background-position:0 60px,0 0}
  .hd{display:flex;align-items:flex-end;gap:16px;padding-bottom:14px;border-bottom:2px solid var(--fg)}
  .no{display:grid;gap:8px}
  .no small{font:700 8.5px/1 var(--f-mono);letter-spacing:.24em;color:var(--fg2)}
  .no b{font:600 30px/1.1 var(--f-zhs);letter-spacing:.12em}
  .hd .tag{margin-left:auto}
  @media (max-width:860px){.wo-form{padding:16px 12px}.wo-sheet1{padding:18px 16px;background-image:none}}
</style>
