<script>
  let { html, lead = false } = $props();
</script>

<div class="gd-body" class:lead>{@html html}</div>

<style>
  .gd-body{--o:var(--warn);padding:2px 20px 16px 37px;font:13px/1.8 var(--f-zh);color:var(--fg2);overflow-wrap:anywhere}
  .gd-body.lead{padding:14px 2px 10px}
  :global(:root:lang(en)) .gd-body{font-family:var(--f-ui);line-height:1.7}
  .gd-body :global(p){margin:0 0 10px}
  .gd-body :global(b){color:var(--fg)}
  .gd-body :global(code){padding:1px 5px;background:var(--ink2);font:500 11.5px/1.6 var(--f-mono);color:var(--fg)}
  .gd-body :global(.hpcode){margin:0 0 12px;padding:10px 12px;background:var(--ink2);font:500 11.5px/1.65 var(--f-mono);color:var(--fg);white-space:pre-wrap;overflow-x:auto}
  .gd-body :global(.hptab){width:100%;margin:0 0 12px;border-collapse:collapse}
  .gd-body :global(.hptab td){padding:8px 10px;border-top:1px solid var(--line2);vertical-align:top}
  .gd-body :global(.hptab tr:last-child td){border-bottom:1px solid var(--line2)}
  .gd-body :global(.hptab td:first-child){width:30%;color:var(--fg)}
  .gd-body :global(.hpwarn){margin-top:4px;padding-left:10px;border-left:2px solid var(--warn);color:var(--warn);font-weight:700}
  .gd-body :global(.hpq){margin:0 0 8px;font:600 17px/1.4 var(--f-zhs);letter-spacing:.12em;color:var(--fg)}
  .gd-body :global(ul){margin:0 0 10px;padding-left:18px}
</style>
