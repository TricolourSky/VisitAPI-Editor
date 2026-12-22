<script>
  let { no, cap, title, sub } = $props();
</script>

<header class="ph">
  <div class="ph-tl">
    <div class="ph-k"><span class="tag">SEC {no}</span><span class="tag-sub">{cap}</span></div>
    <h2 class="ph-t">{title}</h2>
    <div class="ph-sub"><i class="dash"></i><span>{sub}</span><i class="xs"></i></div>
  </div>
  <b class="ph-num" aria-hidden="true">{no}</b>
</header>

<style>
  .ph{position:relative;display:flex;align-items:flex-end;gap:24px;margin:0 0 26px;padding:6px 0 18px;border-bottom:1px solid var(--line2)}
  .ph-tl{position:relative;z-index:1;min-width:0}
  .ph-k{display:flex;align-items:center;margin-bottom:16px}
  .ph-t{margin:0;font:600 44px/1 var(--f-zhs);letter-spacing:.34em;color:var(--fg)}
  :global(:root:lang(en)) .ph-t{font:italic 400 58px/.9 var(--f-serif);letter-spacing:0}
  .ph-sub{display:flex;align-items:center;gap:12px;margin-top:16px;font:500 14px/1.3 var(--f-zhs);letter-spacing:.3em;color:var(--fg2)}
  :global(:root:lang(en)) .ph-sub{letter-spacing:.06em}
  .ph-sub .dash{flex:none;width:30px;height:1px;background:var(--fg)}
  .ph-sub .xs{flex:none;width:9px;height:9px;color:var(--acc);--xw:.9px}
  .ph-num{position:absolute;right:0;bottom:-18px;color:rgba(var(--acc-rgb),.05);-webkit-text-stroke:1.2px rgba(var(--acc-rgb),.45);font:400 200px/.8 var(--f-serif);letter-spacing:-.02em;pointer-events:none;user-select:none}
</style>
