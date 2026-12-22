<script>
  import PageHead from './PageHead.svelte';
  import { tt } from './lib/i18n.js';
  import { api, post } from './lib/api.js';
  import { ui, setPref } from './lib/prefs.svelte.js';
  import { acts, shell, skinTo, askBox, sayBox, confirmBox, go } from './lib/shell.svelte.js';
  import { anyDirty } from './pages/index.js';

  let { hidden } = $props();
  const t = tt({
    zh:{setIntroT:'开场动画', setIntroD:'进编辑器时播放一次。点右边现在重播，会回到对话页。', setIntroOff:'动效关着的时候不播放开场。', setIntroBtn:'重播开场',
      setPj:'工程', pjWs:'工作区', pjQ:'任务库', pjM:'服装·货架库', pj_cur:'当前组合', pj_save:'存成工程', pj_gone:'文件不在了', pj_go:'打开', pj_none:'还没有最近的工程',
      pj_open:'打开工程文件', pj_open_d:'三个库一次切换到位；最近用过的直接点上面那排', pj_ask_path:'工程文件存到哪？（.vaproj 结尾的完整路径）', pj_saved:'已存成工程：{0}',
      pj_fail:'工程操作失败：{0}', pj_ask_open:'要打开的 .vaproj 完整路径', pj_dirty:'有没保存的改动，切换工程会把它们丢掉。继续？', pj_done:'工程已切换：{0}。界面会重新载入。',
      pj_unset:'未设置', pj_my:'我的工程'},
    en:{setIntroT:'Opening', setIntroD:'Plays once when the editor starts. Replay it now; it takes you to the dialogue page.', setIntroOff:'The opening doesn’t play while motion is off.', setIntroBtn:'Replay opening',
      setPj:'PROJECT', pjWs:'Workspace', pjQ:'Quest library', pjM:'Outfit & assort library', pj_cur:'Current setup', pj_save:'Save as project', pj_gone:'file is gone', pj_go:'Open', pj_none:'No recent projects yet',
      pj_open:'Open a project file', pj_open_d:'Switches all three folders at once; recent ones are one click above', pj_ask_path:'Where to save the project file? (full path ending in .vaproj)', pj_saved:'Project saved: {0}',
      pj_fail:'Project operation failed: {0}', pj_ask_open:'Full path of the .vaproj to open', pj_dirty:'There are unsaved changes; switching projects will discard them. Continue?', pj_done:'Project switched: {0}. The interface reloads.',
      pj_unset:'Not set', pj_my:'my-project'}
  });
  acts.set = {foot:() => t('setFoot')};
  const SKINS = [['azure', '苍', 'Azure', '--m:#8291b8;--p:#fbfcff;--n:#303f68;--a:#3e62c8;--ch:#30333e'],
    ['crimson', '赤', 'Crimson', '--m:#a88c93;--p:#fffcfc;--n:#5a2633;--a:#c4304a;--ch:#332d30']];
  let pj = $state(null);
  const pjLoad = () => api('/api/project').then(d => { pj = d; }, () => { pj = {current:{}, recent:[]}; });
  $effect(() => { if (!hidden) pjLoad(); });
  function replay(){ go('dlg'); shell.boot++; }
  async function pjSave(){
    const def = (pj?.eft ? pj.eft + '\\' : '') + t('pj_my') + '.vaproj';
    const p = await askBox(t('pj_ask_path'), def); if (!p) return;
    post('/api/project/save', {path:p})
      .then(d => { sayBox(t('pj_saved', d.path)); pjLoad(); }, e => sayBox(t('pj_fail', String(e.message).slice(0, 120))));
  }
  async function pjOpen(path){
    if (!path) return;
    if (anyDirty() && !await confirmBox(t('pj_dirty'))) return;
    try {
      const d = await post('/api/project/open', {path});
      await sayBox(t('pj_done', d.name || ''));
      Object.keys(acts).forEach(k => { if (acts[k]) acts[k].dirty = () => false; });
      location.reload();
    } catch (e){ sayBox(t('pj_fail', String(e.message).slice(0, 120))); }
  }
</script>

{#snippet seg(k, opts)}
  <div class="seg" role="group">
    {#each opts as [v, label]}<button type="button" aria-pressed={ui[k] === v} onclick={() => setPref(k, v)}>{label}</button>{/each}
  </div>
{/snippet}
{#snippet path(label, p)}<span class="path" class:none={!p}>{label} · {p || t('pj_unset')}</span>{/snippet}

<section class="page" {hidden} aria-label={t('set_title')}>
  <PageHead no="//" cap={t('set_lede')} title={t('set_title')} sub={t('setSub')} />
  <div class="ph-grid">
    <section class="pcard tall">
      <div class="pc-hd"><b>APPEARANCE</b><small>{t('setApp')}</small><span>REF.A001</span></div>
      <div class="prow"><div class="lb"><b>{t('set_theme')}<small>THEME</small></b><span>{t('set_theme_d')}</span></div>
        <div class="skins">
          {#each SKINS as [sk, zh, en, pal]}
            <button class="skin" type="button" aria-pressed={ui.skin === sk} style={pal} onclick={() => skinTo(sk)}>
              <span class="pv"><i class="c"></i><i class="t"></i><i class="a"></i><i class="s"></i><i class="r"></i></span>
              <b>{zh}<small>{en}</small></b>{#if ui.skin === sk}<em>{t('setInUse')}</em>{/if}
            </button>
          {/each}
        </div></div>
      <div class="prow"><div class="lb"><b>{t('motion')}<small>MOTION</small></b><span>{t('setMotionD')}</span></div>
        {@render seg('motion', [[true, t('setOn')], [false, t('setOff')]])}</div>
      <div class="prow"><div class="lb"><b>{t('setIntroT')}<small>OPENING</small></b><span>{t(ui.motion ? 'setIntroD' : 'setIntroOff')}</span></div>
        <button class="pbtn" type="button" disabled={!ui.motion} onclick={replay}><svg class="pl" viewBox="0 0 10 10" aria-hidden="true"><path d="M2 1v8l7-4z"/></svg>{t('setIntroBtn')}</button></div>
    </section>
    <section class="pcard">
      <div class="pc-hd"><b>LOCALE</b><small>{t('setLoc')}</small><span>REF.L002</span></div>
      <div class="prow"><div class="lb"><b>{t('set_lang_t')}<small>INTERFACE</small></b><span>{t('set_lang_d')}</span></div>
        {@render seg('lang', [['zh', '中文'], ['en', 'English']])}</div>
    </section>
    <section class="pcard">
      <div class="pc-hd"><b>PROJECT</b><small>{t('setPj')}</small><span>REF.P003</span></div>
      <div class="prow"><div class="lb"><b>{t('pj_cur')}<small>.VAPROJ</small></b>
          {@render path(t('pjWs'), pj?.current?.root)}{@render path(t('pjQ'), pj?.current?.quests)}{@render path(t('pjM'), pj?.current?.mods)}</div>
        <button class="pbtn" type="button" onclick={pjSave}>{t('pj_save')}</button></div>
      {#each pj?.recent || [] as r}
        <div class="prow"><div class="lb"><b>{r.name}</b><span class="path" class:none={!r.ok}>{r.path}{r.ok ? '' : ' · ' + t('pj_gone')}</span></div>
          {#if r.ok}<button class="pbtn" type="button" onclick={() => pjOpen(r.path)}>{t('pj_go')}</button>{/if}</div>
      {:else}<div class="prow"><div class="lb"><span>{t('pj_none')}</span></div></div>{/each}
      <div class="prow"><div class="lb"><b>{t('pj_open')}<small>OPEN</small></b><span>{t('pj_open_d')}</span></div>
        <button class="pbtn" type="button" onclick={async () => pjOpen((await askBox(t('pj_ask_open'), ''))?.trim())}>{t('pj_go')}</button></div>
    </section>
  </div>
</section>

<style>
  .seg{flex:none;display:flex;box-shadow:inset 0 0 0 1px var(--line3)}
  .seg button{height:34px;padding:0 16px;font:600 12.5px/1 var(--f-zh);letter-spacing:.1em;color:var(--fg2);transition:background .2s,color .2s}
  .seg button[aria-pressed="true"]{background:var(--tag);color:var(--tag-ink)}
  .seg button:not([aria-pressed="true"]):hover{color:var(--acc-hi)}
  .skins{flex:none;display:flex;gap:12px}
  .skin{position:relative;display:grid;gap:9px;width:170px;padding:8px 8px 11px;background:var(--plate);box-shadow:inset 0 0 0 1px var(--line2);text-align:left;transition:box-shadow .2s}
  .skin:hover{box-shadow:inset 0 0 0 1px var(--fg3)}
  .skin[aria-pressed="true"]{box-shadow:inset 0 0 0 2px var(--acc)}
  .pv{position:relative;display:block;height:76px;overflow:hidden;background:var(--m)}
  .pv i{position:absolute;display:block}
  .pv .c{left:9px;top:9px;bottom:9px;right:52px;background:var(--p)}
  .pv .t{left:17px;top:18px;width:46px;height:7px;background:var(--n)}
  .pv .a{left:17px;top:31px;width:16px;height:4px;background:var(--a)}
  .pv .r{right:9px;top:9px;bottom:9px;width:36px;background:var(--ch)}
  .pv .s{left:17px;right:60px;bottom:17px;height:0;border-top:1px dashed var(--n);opacity:.5}
  .skin b{display:flex;align-items:baseline;gap:8px;padding:0 2px;font:600 15px/1 var(--f-zhs)}
  .skin b small{font:italic 400 13px/1 var(--f-serif);color:var(--fg3)}
  .skin em{position:absolute;right:10px;bottom:12px;font:700 8px/1 var(--f-mono);font-style:normal;letter-spacing:.2em;color:var(--acc)}
  .pbtn .pl{width:10px;height:10px;fill:currentColor;stroke:none}
  .path{display:block;margin-top:2px;font:500 11px/1.5 var(--f-mono);color:var(--fg2);word-break:break-all}
  .path.none{color:var(--fg3)}
  @media (max-width:860px){.prow{flex-wrap:wrap}.skins{flex-wrap:wrap}}
</style>
