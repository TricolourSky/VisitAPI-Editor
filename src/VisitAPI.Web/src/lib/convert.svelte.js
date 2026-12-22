// 4.1.6 剧本一键转成 5.0 的网页这一半：
// - 横幅上的「转换成 5.0」：工作区里那份 4.1.6 剧本就地转（写出 5.0 的 .dlg + 每种语言一份 .loc，原来那份进备份，原件另存进编辑器备份文件夹的 4.1.6原件\）；
// - 选剧本那张卡上的「从 4.1.6 导入」：后台弹系统的选文件窗口 → 先只读预览 →「导入并转换」（连用到的背景、语音、抉择窗的图一起拷进内容包），
//   工作区里已经有同名的先问；横幅上的「不导入」回到原来那份。
// 接口在后台 ConvertApi.cs；预览本身（只能看、被改了整份退回）在 dialogue.svelte.js。
// 转完 / 导入完照常打开那份剧本（现在是 5.0，可编辑），再编译一次（buildNow）。
import { api } from './api.js';
import { dlg, openFile, showPreview, closeDoc, loadAssets } from './dialogue.svelte.js';
import { buildNow } from './build.svelte.js';
import { confirmBox, sayBox, toast } from './shell.svelte.js';
import { linksRescan } from '../shared/quest/index.js';
import { t } from '../dialogue/copy.js';

/* 有请求在路上：横幅和选剧本卡上的按钮灰掉，别连点两次（选文件窗口开着的那一阵也算） */
export const cv = $state({busy:false});
const enc = encodeURIComponent;
/* 换掉 4.1.6 剧本时原件另存的文件夹（编辑器备份文件夹下，后台 ConvertApi.KeepDir）。名字就是中文，英文界面也照写：拿占位符填进文案 */
export const KEEP = '4.1.6原件\\';
/* 后台回的路径用 /，给 Windows 的作者看换成 \ */
const slash = p => String(p || '').replace(/\//g, '\\');
/* api() 碰到非 2xx 抛 Error(回包原文)（lib/api.js）：JSON 回包取出来（error 码、name、locs、errors…）；纯文本（500 的原因）回 {} */
const errOf = e => { try { return JSON.parse(e.message) || {}; } catch (x) { return {}; } };
/* 后台报告里的 `{记号}` 换成界面语言的整句（编辑器自己加的错误「没有能用的 trader 行」后台写成 {no_trader}，文案 cv_why_no_trader；
   转换器自己的错误、警告后台已经照界面语言出了（请求带的 X-Lang），照原样）。横幅的错误 / 警告列表、「一个文件都没写」那句都过它 */
export const cvWhy = s => String(s).replace(/\{(\w+)\}/g, (m, k) => t('cv_why_' + k) === 'cv_why_' + k ? m : t('cv_why_' + k));

/* 发一个不带 body 的 POST（这几个接口都只认查询串）。回 {d: 回包} 或 {e: 错误, j: 错误回包} */
async function send(url){
  cv.busy = true;
  try { return {d:await api(url, {method:'POST'})}; }
  catch (e){ return {e, j:errOf(e)}; }
  finally { cv.busy = false; }
}
/* 没成：认得的错误码各说一句（cv_e_<码>），认不得的照抄后台的原因。again = 预览过期了（stale：打开 / 预览之后文件在别处改过）
   或者已经不是 4.1.6 了，重新读一遍；codes = 哪几个码要重读 */
async function failed(r, again, codes){
  const code = r.j.error || '', key = 'cv_e_' + code, arg = r.j.name || r.j.file || (r.j.errors || []).map(cvWhy).join(' ');
  toast(code && t(key) !== key ? t(key, arg) : t('cv_fail', String(r.e.message || r.e)), 'bad');
  if (again && codes.includes(code)) await again().catch(() => {});
  return false;
}
/* 写完：照常打开那份剧本（现在是 5.0），任务页的挂接表跟上（它接 / 交的任务以前没算进去），再编译一次。
   重新打开出了错（读盘读不动之类）：文件已经写好了，别说「没转成」。kind = 'ok' 绿色提示；'box' = 导入有素材没拷进来，改用一张点「知道了」
   才关的卡把话说完（2.8 秒的提示看不完，导入后横幅又没了）—— 不等它关，编译照常跑 */
async function opened(path, say, kind = 'ok'){
  try { await openFile(path); } catch (e){ toast(t('cv_reopen', String(e.message || e)), 'bad'); }
  linksRescan();
  if (kind === 'box') sayBox(say, {ok:t('cv_imp_ok')}); else toast(say, kind);
  await buildNow();
  return true;
}

/* 「转换成 5.0」：工作区里这份就地转。stamp / root 是打开时 GET /api/dlg 给的（乐观锁，同存盘）。
   提示里说原件另存在哪（回包 kept：备份文件夹 4.1.6原件\ 里的完整路径） */
export async function convertHere(){
  const c = dlg.conv; if (c?.kind !== 'here' || !c.rep.ok || cv.busy) return false;
  const r = await send('/api/dlg/convert?path=' + enc(c.path) + '&stamp=' + enc(c.stamp ?? '') + (c.root != null ? '&root=' + enc(c.root) : ''));
  if (r.e) return failed(r, () => openFile(c.path), ['stale', 'not_old']);
  const n = r.d.moved?.length || 0;
  return opened(r.d.path, t(n ? 'cv_done_m' : 'cv_done', r.d.files.length, n, slash(r.d.kept)));
}

/* 「从 4.1.6 导入」：后台弹系统的选文件窗口（*.dlg）。选了 → 预览；取消、窗口已经开着一个 → 安静地回到原样；
   没有窗口的模式（--no-browser / --browser）说一句 */
export async function importPick(){
  if (cv.busy) return false;
  const r = await send('/api/pick');
  if (r.j?.error === 'no_window'){ toast(t('cv_nowin'), 'bad'); return false; }
  if (r.e){ if (r.j.error !== 'pick_busy') toast(t('cv_fail', String(r.e.message || r.e)), 'bad'); return false; }
  return r.d?.file ? importPeek(r.d.file) : false;
}
/* 预览外面那份（GET /api/dlg/import，什么都不写）。开着的剧本有改动没存：预览拿到了再问要不要丢掉（选错文件、不能导的就不用问）。
   again = 预览过期了重读一遍（预览本来就不能改，不用再问） */
export async function importPeek(file, again = false){
  let d;
  try { d = await api('/api/dlg/import?file=' + enc(file)); }
  catch (e){ return failed({e, j:errOf(e)}, null, []); }
  if (!again && dlg.dirty && !await confirmBox(t('confirm_discard'), {ok:t('o_discard'), cancel:t('o_keep')})) return false;
  const prev = dlg.conv?.kind === 'import' ? dlg.conv.prev : dlg.path;
  showPreview(d, {kind:'import', file:d.file, name:d.name, target:d.target, assets:d.assets, prev});
  return true;
}
/* 「导入并转换」：转好写进工作区 + 把用到的素材拷进内容包（只新增、不覆盖）。工作区里已经有同名的 .dlg → 后台 409 exists：
   先问（existsAsk，带上会被换掉的译文份数），确定才带 overwrite 再发；取消什么都不动 */
export async function importGo(overwrite = false){
  const c = dlg.conv; if (c?.kind !== 'import' || !c.rep.ok || cv.busy) return false;
  const r = await send('/api/dlg/import?file=' + enc(c.file) + '&stamp=' + enc(c.stamp ?? '') + (overwrite ? '&overwrite=true' : ''));
  if (r.j?.error === 'exists' && !overwrite){
    const [ask, okKey] = existsAsk(r.j, c);
    if (!await confirmBox(ask, {ok:t(okKey)})) return false;
    return importGo(true);
  }
  if (r.e) return failed(r, () => importPeek(c.file, true), ['stale']);
  loadAssets();   /* 新拷来的背景 / 语音，舞台上才认得 */
  return opened(r.d.path, ...importSaid(r.d));
}
/* 同名冲突时问的那句话和确定按钮（j = 409 的回包，c = 预览）。工作区里那份是空文件：导入走新建、不留整捆的备份、还原页上没有它的票 ——
   别说「换下来的进备份，还原页能换回」，残留的译文另说一句，按钮也不叫「整捆换掉」；是 4.1.6 的：说原件另存进备份文件夹的 4.1.6原件\ */
function existsAsk(j, c){
  const name = j.name || c.name, locs = j.locs ?? 0;
  if (j.blank ?? c.target?.blank) return [t('cv_exists_blank', name, locs ? t('cv_to_blank_l', locs) : ''), 'cv_exists_blank_ok'];
  const old = j.old ?? c.target?.old;
  return [t('cv_exists', name, t(old ? 'cv_k416' : 'cv_k50'), locs, old ? t('cv_to_keep', KEEP) : ''), 'cv_exists_ok'];
}
/* 导入以后横幅就没了：接着说工作区里换下来的 4.1.6 原件另存在哪、哪些素材没拷进来（同名不同、4.1.6 那边也没有、名字跑出文件夹、
   拷失败）。回 [话, 'ok' | 'box']：都拷了 = 一句绿色提示；有没拷进来的 = 一张卡，一行一类列全（提示 2.8 秒看不完）。
   每类后面不补句号：拷失败的原因自己带着「.」 */
function importSaid(d){
  const a = d.assets || {}, list = x => x.join(t('list_sep'));
  const head = t('cv_imp_done', d.path, d.files.length, a.copy?.length || 0) + (d.kept ? t('cv_imp_kept', slash(d.kept)) : '');
  const skip = ['differ', 'missing', 'bad', 'failed'].filter(k => a[k]?.length).map(k => '· ' + t('cv_imp_' + k, list(a[k])));
  return skip.length ? [[head.trim(), t('cv_imp_skip_h'), ...skip].join('\n'), 'box'] : [head, 'ok'];
}
/* 「不导入」：回到导入前开着的那份（没有、或者打不开了 = 什么都不开） */
export async function importDrop(){
  const c = dlg.conv; if (c?.kind !== 'import' || cv.busy) return;
  if (c.prev){ try { if (await openFile(c.prev)) return; } catch (e) {} }
  closeDoc();
}
