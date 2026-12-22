<script>
  // 4.1.6 原文，只能看：有 5.0 做不到的写法时后台不给转换后的样子（照 dlgconvert「有错就不转」，不拿少了几个词的样子糊弄人），
  // 作者照样要能看自己的剧本 —— 摆在横幅下面，行号照文件，横幅上「第 N 行：…」（英文界面「Line N: …」）点名的行标出来（5.0 做不到的红、认不出的黄）。
  // 对话页原有的「查看 .DLG」（Source.svelte）是写进文件的 5.0 样子，这里是盘上的 4.1.6 原文，只读，不能改。
  import { dlg } from '../lib/dialogue.svelte.js';
  import { t } from './copy.js';

  const c = $derived(dlg.conv);
  /* 分行照转换器（File.ReadAllLines：\r\n、单个 \r、\n 都算一行，最后那个换行后面不算一行），报告里的「第 N 行」才对得上这里的行号；
     别只认 \r?\n：老 Mac 换行（单个 \r）的两行会并成一行，标红标到别的行上 */
  const lines = $derived(String(c.text ?? '').replace(/(\r\n|\r|\n)$/, '').split(/\r\n|\r|\n/));
  /* 报告里点名的行：错误压过警告 */
  const marks = $derived.by(() => {
    const m = new Map(), at = s => { const x = /^(?:第 (\d+) 行|Line (\d+):)/.exec(String(s)); return Number(x?.[1] || x?.[2] || 0); };
    c.rep.warnings.forEach(s => { if (at(s)) m.set(at(s), 'w'); });
    c.rep.errors.forEach(s => { if (at(s)) m.set(at(s), 'e'); });
    return m;
  });
</script>

<section class="cvtext" aria-label={t('cv_src')}>
  <div class="ct-hd"><span class="k">4.1.6</span><b>{t('cv_src')}</b><span class="sub">{c.kind === 'import' ? c.file : dlg.path}</span></div>
  <p class="ct-note">{t('cv_src_d')}</p>
  <pre class="code">{#each lines as l, i}<span class="l {marks.get(i + 1) || ''}">{l || ' '}</span>{/each}</pre>
</section>

<style>
  .cvtext{grid-column:1/-1;grid-row:2;display:grid;grid-template-rows:auto auto minmax(0,1fr);min-height:0;min-width:0;margin:14px 30px 16px;background:var(--plate);
    box-shadow:0 0 0 1px var(--line2),0 18px 40px var(--sh)}
  .ct-hd{display:flex;align-items:center;gap:12px;height:34px;padding-right:12px;background:var(--tag);color:var(--tag-ink);min-width:0}
  .ct-hd .k{align-self:stretch;display:flex;align-items:center;padding:0 10px;background:var(--bad);color:#fff;font:700 9px/1 var(--f-mono);letter-spacing:.2em}
  .ct-hd b{flex:none;font:600 12.5px/1 var(--f-zh)}
  .ct-hd .sub{min-width:0;font:500 11px/1 var(--f-mono);opacity:.75;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
  .ct-note{margin:0;padding:9px 14px;font:11.5px/1.5 var(--f-zh);color:var(--fg3);border-bottom:1px solid var(--line)}
  /* 同「查看 .DLG」的排法：行号在左边，正文照原样换行 */
  .code{margin:0;overflow:auto;padding:10px 0 30px;font:12px/1.7 var(--f-mono);counter-reset:ln;color:var(--fg);user-select:text}
  .l{display:block;position:relative;padding:0 14px 0 54px;white-space:pre-wrap;word-break:break-all}
  .l::before{counter-increment:ln;content:counter(ln);position:absolute;left:0;width:38px;text-align:right;color:var(--fg3);opacity:.7}
  .l.e{background:color-mix(in srgb,var(--bad) 12%,transparent);box-shadow:inset 3px 0 0 var(--bad)}
  .l.w{background:color-mix(in srgb,var(--warn) 10%,transparent);box-shadow:inset 3px 0 0 var(--warn)}
  @media (max-width:860px){.cvtext{margin:10px 8px}}
</style>
