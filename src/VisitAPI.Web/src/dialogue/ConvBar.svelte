<script>
  // 4.1.6 剧本的横幅：对话页打开 / 导入 4.1.6 写法的剧本时挂在顶上，说清下面是转换成 5.0 之后的样子、还没存、只能看。转换报告（节点 / 句子 /
  // 语言 / 触发点的数目；5.0 没有对应或做不到的写法逐条列，每条写着怎么处理）可以收起，有做不到的写法时一直摊开；导入的再加上从哪来、
  // 工作区里有没有同名的、素材清单。按钮「转换成 5.0」/「导入并转换」（有做不到的写法时点不了），导入的还有「不导入」，做的事在 lib/convert.svelte.js。
  import { dlg } from '../lib/dialogue.svelte.js';
  import { cv, convertHere, importGo, importDrop, KEEP, cvWhy } from '../lib/convert.svelte.js';
  import { t } from './copy.js';

  const c = $derived(dlg.conv), r = $derived(c.rep), imp = $derived(c.kind === 'import');
  let open = $state(true);
  const list = a => (a || []).join(t('list_sep'));
  const langs = $derived(r.langs.length ? t('cv_langs', r.langs.length, r.langs.join(' · ')) : t('cv_langs0'));
  /* 素材清单（导入）：要拷 / 已有一样的 / 同名不同内容不拷 / 4.1.6 那边也没有，另有名字跑出子文件夹的、读不动的（后台 ScriptAssets.Plan） */
  const KINDS = ['copy', 'same', 'differ', 'missing', 'bad', 'failed'];
  const assets = $derived(imp ? KINDS.map(k => [k, c.assets?.[k] || []]).filter(([, a]) => a.length) : []);
  /* 导入写到哪：工作区里没有同名的 = 新建；有 = 整捆换掉（说是 5.0 的还是 4.1.6 的、几份译文）；选的就是工作区里那份 = 就地转。
     那份是空文件 = 直接写进去，没有整捆的票，残留的译文各自留一份；换掉的是 4.1.6 的 = 原件另存进编辑器备份文件夹的 4.1.6原件\ */
  const to = $derived(!imp ? '' : !c.target?.exists ? t('cv_to_new', c.name) : c.target.same ? t('cv_to_same', KEEP)
    : c.target.blank ? t('cv_to_blank', c.name) + (c.target.locs ? t('cv_to_blank_l', c.target.locs) : '')
    : t('cv_to_old', c.name, t(c.target.old ? 'cv_k416' : 'cv_k50'), c.target.locs) + (c.target.old ? t('cv_to_keep', KEEP) : ''));
  const not24 = $derived(imp && !/^[0-9a-f]{24}\.dlg$/i.test(c.name || ''));
  const go = () => imp ? importGo() : convertHere();
</script>

<section class="cvbar" class:bad={!r.ok} aria-label={t(imp ? 'cv_imp_t' : 'cv_here_t')}>
  <div class="cv-hd">
    <span class="k">4.1.6</span>
    <b class="cv-t">{t(imp ? 'cv_imp_t' : 'cv_here_t')}</b>
    <span class="cv-ro">{t('cv_ro_tag')}</span>
    <span class="cv-st">{t('cv_stat', r.nodes, r.lines, langs, r.triggers)}</span>
    {#if r.ok}<button class="cv-more" type="button" data-cv="more" aria-expanded={open} onclick={() => { open = !open; }}>{t(open ? 'cv_rep_shut' : 'cv_rep_open')}</button>{/if}
    {#if imp}<button class="pbtn cv-drop" type="button" data-cv="drop" disabled={cv.busy} onclick={importDrop}>{t('cv_drop')}</button>{/if}
    <button class="pbtn ink cv-go" type="button" data-cv="go" disabled={!r.ok || cv.busy} title={r.ok ? null : t('cv_go_no')} onclick={go}>{t(imp ? 'cv_imp_go' : 'cv_go')}</button>
  </div>
  {#if open || !r.ok}
    <div class="cv-rep">
      {#if imp}
        <p class="cv-ln cv-from" title={c.file}>{t('cv_from')}<code>{c.file}</code></p>
        <p class="cv-ln cv-to">{to}{#if not24}<em>{t('cv_not24')}</em>{/if}</p>
      {/if}
      {#if r.errors.length}
        <h4 class="cv-h e">{t('cv_err_h', r.errors.length)}</h4>
        <ul class="cv-ul e">{#each r.errors as x}<li>{cvWhy(x)}</li>{/each}</ul>
      {/if}
      {#if r.warnings.length}
        <h4 class="cv-h w">{t('cv_warn_h', r.warnings.length)}</h4>
        <ul class="cv-ul w">{#each r.warnings as x}<li>{cvWhy(x)}</li>{/each}</ul>
      {/if}
      {#if r.ok}<p class="cv-ln cv-files">{t('cv_files', list(r.files))}{#if r.moved.length}{t('cv_moved', list(r.moved))}{/if}{imp ? '' : t('cv_bak_here', KEEP)}</p>{/if}
      <p class="cv-ln dim">{r.questFiles ? t('cv_q', r.questFiles) : t('cv_q0')}{#if r.questWarn.length}{t('cv_qwarn', list(r.questWarn))}{/if}</p>
      {#if imp}
        <h4 class="cv-h">{t('cv_a_h')}</h4>
        {#each assets as [k, a]}<p class="cv-a {k}"><i>{t('cv_a_' + k, a.length)}</i><span>{list(a)}</span></p>
        {:else}<p class="cv-ln dim">{t('cv_a_none')}</p>{/each}
      {/if}
    </div>
  {/if}
</section>

<style>
  /* 一条挂在对话页顶上的吊牌：左边一块铜色的「4.1.6」，这份还没存、只能看；有 5.0 做不到的写法时换成砖红 */
  .cvbar{grid-area:bar;position:relative;z-index:5;min-width:0;background:var(--plate);box-shadow:0 0 0 1px var(--line2),0 10px 26px var(--sh);border-left:3px solid var(--warn)}
  .cvbar.bad{border-left-color:var(--bad)}
  .cv-hd{display:flex;align-items:center;gap:12px;min-height:44px;padding:5px 12px 5px 0;min-width:0}
  .cv-hd .k{align-self:stretch;display:flex;align-items:center;padding:0 12px;background:var(--warn);color:#fff;font:700 10px/1 var(--f-mono);letter-spacing:.2em}
  .cvbar.bad .cv-hd .k{background:var(--bad)}
  .cv-t{min-width:0;font:600 13px/1.4 var(--f-zh);color:var(--fg)}
  .cv-ro{flex:none;padding:3px 7px;box-shadow:inset 0 0 0 1px var(--line3);font:600 11px/1 var(--f-zh);color:var(--fg2)}
  .cv-st{flex:1;min-width:0;font:500 12px/1.4 var(--f-zh);color:var(--fg2);white-space:nowrap;overflow:hidden;text-overflow:ellipsis}
  .cv-more{flex:none;padding:4px 2px;font:600 12px/1 var(--f-zh);color:var(--fg2);border-bottom:1px solid var(--line3)}
  .cv-more:hover{color:var(--acc-hi);border-color:var(--acc)}
  .cv-go{flex:none}
  .cv-rep{max-height:32vh;overflow-y:auto;padding:2px 16px 12px 18px;border-top:1px solid var(--line)}
  .cv-ln{margin:8px 0 0;font:12px/1.6 var(--f-zh);color:var(--fg2);word-break:break-all}
  .cv-ln.dim{color:var(--fg3)}
  .cv-ln code{margin-left:6px;font:500 11.5px/1.5 var(--f-mono);color:var(--fg)}
  .cv-ln em{display:block;font-style:normal;color:var(--warn)}
  .cv-h{display:flex;align-items:center;gap:8px;margin:12px 0 4px;font:700 12px/1.4 var(--f-zh);color:var(--fg)}
  .cv-h.e{color:var(--bad)}
  .cv-h.w{color:var(--warn)}
  .cv-ul{margin:0;padding:0 0 0 18px;font:12px/1.6 var(--f-zh);color:var(--fg)}
  .cv-ul li{margin:2px 0;word-break:break-all}
  .cv-ul.e li::marker{color:var(--bad)}
  .cv-ul.w li::marker{color:var(--warn)}
  .cv-a{display:grid;grid-template-columns:minmax(150px,auto) minmax(0,1fr);gap:10px;margin:4px 0 0;font:12px/1.55 var(--f-zh)}
  .cv-a i{font-style:normal;font-weight:600;color:var(--fg2)}
  .cv-a span{font:500 11.5px/1.55 var(--f-mono);color:var(--fg);word-break:break-all}
  .cv-a.differ i,.cv-a.missing i{color:var(--warn)}
  .cv-a.bad i,.cv-a.failed i{color:var(--bad)}
  /* 窄了统计挪到第二行，不藏（几个节点 / 几句是报告的一部分） */
  @media (max-width:1320px){.cv-hd{flex-wrap:wrap}.cv-st{order:9;flex-basis:100%;padding-left:12px;white-space:normal}}
  @media (max-width:860px){.cv-hd{padding-left:12px}.cv-hd .k{align-self:auto;height:24px}}
</style>
