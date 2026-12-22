import { api, post, errText } from './api.js';
import { fromServer, npcAt, okName } from './dlg.js';
import { routeOf } from './route.js';
import { docJson, docSnap, issues, isExt, adoptAliases, headSnap, blankNode } from './dlgedit.js';
import { moBad } from './motion.js';
import { settlePv, questOf, hasNode } from './trig.js';
import { confirmBox, toast } from './shell.svelte.js';
import { loadKinds, kindOf, qlabel, qget, doneOwner } from './questref.svelte.js';
import { Q, load as loadQuests, save as saveQuests, linksRescan, qt } from '../shared/quest/index.js';
import { buildNow, buildIssues } from './build.svelte.js';
import { t } from '../dialogue/copy.js';

class Dialogue {
  doc = $state(null);
  cast = $state.raw([]);              /* 藏身处角色开口的节点（loadCast）：路线图当入口 */
  R = $derived(this.doc ? routeOf(this.doc, this.cast) : null);
  snap = $derived(this.doc ? docSnap(this.doc) : '');
  saved = $state('');
  dirty = $derived(!!this.doc && this.snap !== this.saved);
  path = $state('');
  stamp = null; root = null;
  cur = $state('');
  beat = $state(0);
  trail = $state([]);
  ended = $state(false);
  picking = $state(false);
  sheet = $state(null);
  tl = $state('');
  added = $state([]);
  map = $state(false);
  ext = $state({});
  saving = false;
  /* 4.1.6 剧本的预览：null = 平常的剧本。有它时整份只能看，顶上挂横幅（dialogue/ConvBar.svelte）：
     {kind:'here'（工作区里那份）/ 'import'（外面那份）, rep（后台的转换报告 convert）, text（4.1.6 原文）, stamp / root（转换 / 导入带回去），
      path（就地转换）或 file / name / target / assets / prev（导入：外面那份、工作区里的名字、同名的那份、素材清单、导入前开着的剧本），
      doc0（后台给的模型原样：被改了整份退回用）} */
  conv = $state.raw(null);
  rev = $state(0);                    /* 预览被改了、整份退回一次加一：对话页把开着的卡片重建，卡片里输入框的值和模型对得上 */
  ws = $state.raw({ok:false, root:''});
  assets = $state.raw({bg:[], audio:[], choices:[]});
  mo = $state.raw(null);
  moBad = $state('');
  iss = $derived(this.doc ? [...issues(this.doc, this.path, this.R, CARDS), ...buildIssues(this.path)] : []);
}
const CARDS = {extBad:to => extListed(to), kindOf, qn:qlabel, T:t, doneOwner,
  doneOf:q => Q.db?.ok ? (qget(q)?.conditions?.AvailableForFinish || []).filter(c => c.id).map(c => c.id) : undefined,
  motion:(n, k) => moBad(dlg.mo, n, k, t)};
export const dlg = new Dialogue();

export function boot(){
  api('/api/workspace').then(w => { dlg.ws = w; }).catch(() => {});
  loadAssets();
}
/* 内容包里的背景 / 语音 / 抉择窗的图。导入 4.1.6 剧本拷了素材之后再读一次，舞台上才认得新拷来的 */
export function loadAssets(){
  api('/api/assets').then(a => { dlg.assets = {bg:a.bg || [], audio:a.audio || [], choices:a.choices || []}; }).catch(() => {});
}
export async function openFile(path, gotoNode){
  if (dlg.dirty && !await confirmBox(t('confirm_discard'), {ok:t('o_discard'), cancel:t('o_keep')})) return false;
  const d = await api('/api/dlg?path=' + encodeURIComponent(path));
  /* 4.1.6 写法：后台带 convert —— 照常摆出转换后的样子，整份只能看，顶上横幅给「转换成 5.0」。没带 convert 的旧写法
     （旧示例 .dlg.demo：转换只写 .dlg）挡回去 —— 不在这里硬读，读错一次再存一次，剧本就坏了 */
  if (d.convert){ showPreview(d, {kind:'here', path:d.path}); return true; }
  if (d.doc?.old){ toast(t('old_syntax'), 'bad'); return false; }
  putDoc(toModel(d.doc), d, gotoNode, null);
  if (dlg.doc.locked.length) dlg.sheet = {kind:'issues', i:-1};
  return true;
}
/* 后台的模型 → 页面的模型。空文件（使用说明教的新建办法）也给一个能站的节点：start 点名的那个（名字要合 okName，同改名的规矩），
   不然 root。打开剧本、4.1.6 预览「被改了整份退回」都走这里，退回来的和打开时一模一样 */
function toModel(raw){
  const doc = fromServer(raw);
  if (!doc.order.length){
    doc.start = okName(doc.start || '') ? doc.start : 'root';
    doc.nodes[doc.start] = blankNode(doc.start);
    doc.order = [doc.start];
  }
  return doc;
}
/* 摆上舞台：文件、乐观锁（d 的 path / stamp / root）、停在哪个节点，界面上的状态归零。conv = 4.1.6 预览（null = 平常的剧本）；
   doc = null 是什么都不摆（4.1.6 剧本有 5.0 做不到的写法、后台不给模型时，对话页只摆横幅和原文；或者「不导入」又没有原来那份） */
function putDoc(doc, d, gotoNode, conv){
  const first = !doc ? '' : gotoNode && hasNode(doc, gotoNode) ? gotoNode : hasNode(doc, doc.start) ? doc.start : doc.order[0];
  Object.assign(dlg, {doc, conv, cast:[], path:d.path || '', stamp:d.stamp ?? null, root:d.root ?? null, cur:first, beat:0, trail:first ? [first] : [], ended:false,
    picking:false, sheet:null, tl:'', added:[], ext:{}});
  dlg.saved = dlg.snap;
  if (!doc) return;
  loadMotions(doc.trader);
  loadCast(dlg.path);
  extEnsure();
  loadQuests();
  loadKinds();
}
const moSeen = new Map();
function loadMotions(trader){
  dlg.mo = moSeen.get(trader) || null; dlg.moBad = '';
  if (!trader || dlg.mo) return;
  api('/api/dlg/motions?trader=' + encodeURIComponent(trader))
    .then(m => { moSeen.set(trader, m); if (dlg.doc?.trader === trader) dlg.mo = m; }, e => { if (dlg.doc?.trader === trader) dlg.moBad = errText(e); });
}
/* 藏身处角色（内容包 hideout\ 里手写的）对着她按 F 从这份剧本的哪些节点开口：路线图把它们算成入口，不标「没接上」。读不到就当没有 */
function loadCast(path){
  const m = /([^\\/]+)\.dlg$/i.exec(path);
  if (!m) return;
  api('/api/dlg/cast?script=' + encodeURIComponent(m[1])).then(c => { if (dlg.path === path) dlg.cast = c.nodes || []; }).catch(() => {});
}
/* 4.1.6 剧本的预览：后台在内存里转好的模型照常摆上舞台（路线图、台词、各语言译文、触发点都能看），整份只能看。
   有 5.0 做不到的写法时后台不给模型（convert.ok = false），对话页只摆横幅和 4.1.6 原文。
   extra = {kind:'here', path}（工作区里那份）或 {kind:'import', file, name, target, assets, prev}（外面那份，lib/convert.svelte.js） */
export function showPreview(d, extra){
  const conv = {...extra, rep:d.convert, text:d.text ?? '', stamp:d.stamp ?? null, root:d.root ?? null, doc0:JSON.stringify(d.doc)};
  const doc = d.convert.ok ? toModel(d.doc) : null;
  putDoc(doc, {path:extra.kind === 'here' ? d.path : '', stamp:d.stamp, root:d.root}, null, conv);
  if (doc?.locked.length) dlg.sheet = {kind:'issues', i:-1};
}
/* 什么都不开（「不导入」、导入前又没开着别的剧本）：对话页回到「还没打开剧本」，选剧本的卡自己弹出来 */
export function closeDoc(){ putDoc(null, {}, null, null); }
/* 4.1.6 的预览只能看：说一声，指去横幅上的按钮。undo = 改动已经退回了（keepPreview），不然是刚要改（点台词、挂新任务）。
   卡片里连着打字时别一个字一句（toast 2.8 秒才消失） */
let roAt = 0;
export function roSay(undo = false){
  if (Date.now() - roAt < 2800) return;
  roAt = Date.now();
  toast(t(undo ? 'cv_undo' : 'cv_ro', t(dlg.conv?.kind === 'import' ? 'cv_imp_go' : 'cv_go')), 'bad');
}
/* 4.1.6 预览被改了（卡片里打字、加旁白、新节点、改名……页面上哪里改了模型都算）：整份退回打开时的样子，说一声。舞台、路线图照模型重画；
   rev 加一，对话页把开着的卡片重建（卡片的输入框记着自己最后写的值，不重建框里还是改过的字）。对话页的一个 $effect.pre 看着 dirty 调它
   （界面照改过的样子重画之前）；退回来的 snap 就是打开时那份，不会来回转 */
export function keepPreview(){
  const c = dlg.conv; if (!c?.rep.ok || !dlg.dirty) return;
  const doc = toModel(JSON.parse(c.doc0));
  const cur = hasNode(doc, dlg.cur) ? dlg.cur : hasNode(doc, doc.start) ? doc.start : doc.order[0];
  Object.assign(dlg, {doc, cur, trail:dlg.trail.filter(id => hasNode(doc, id)), rev:dlg.rev + 1});
  dlg.saved = dlg.snap;
  roSay(true);
}
export function select(id, beat = 0){
  if (!dlg.doc || !hasNode(dlg.doc, id)) return;
  if (id !== dlg.cur) dlg.sheet = null;
  dlg.cur = id; dlg.beat = beat; dlg.ended = false;
  if (dlg.trail.at(-1) !== id){ dlg.trail.push(id); if (dlg.trail.length > 14) dlg.trail.shift(); }
}
export const sheetOn = (kind, i = -1) => dlg.sheet?.kind === kind && (i < 0 || dlg.sheet.i === i);
export function toggleSheet(kind, i = -1){ dlg.sheet = sheetOn(kind, i) ? null : {kind, i}; }
export function beatsOf(n){
  const at = npcAt(n), b = n.narr.map((x, i) => i < at ? {k:'narr', x, i} : {k:'post', x, i:i - at});
  b.splice(at, 0, {k:'npc'});
  return b;
}

/* ── 这份剧本跳进去的别的剧本：每份读一次（顶层、文件名 = 商人 id），查节点在不在；选项的去向和节点末尾的跳转都查。
   那份还是 4.1.6 写法（回包带 convert）记成 OLD：说「先转换它」，不说「那位商人没有剧本」（一份份转的时候，先转的那份会跳去还没转的那份）；
   不带 convert 的旧写法（.dlg.demo 这类）当没有 ── */
const OLD = 'old', ADDON = 'addon';
export function extEnsure(){
  const ids = new Set(), add = to => { if (isExt(to)) ids.add(to.slice(0, 24)); };
  Object.values(dlg.doc.nodes).forEach(d => { add(d.jump); d.opts.forEach(o => add(o.to)); });
  ids.forEach(tid => {
    if (tid in dlg.ext) return; dlg.ext[tid] = undefined;
    api('/api/dlg?path=' + encodeURIComponent(tid + '.dlg'))
      .then(d => { dlg.ext[tid] = d.convert ? OLD : d.doc?.old ? null : d.doc?.addon ? ADDON : (d.doc?.nodes || []).map(n => n.name); })
      .catch(() => { dlg.ext[tid] = null; });
  });
}
export function extBad(to){
  const s = dlg.ext[to.slice(0, 24)];
  return s === null ? t('ext_nofile') : s === OLD ? t('ext_old') : s === ADDON ? t('ext_addon') : s && !s.includes(to.slice(25)) ? t('ext_nonode') : '';
}
const extListed = to => dlg.ext[to.slice(0, 24)] === ADDON ? '' : extBad(to);

export async function saveAll(){
  /* 4.1.6 的预览不能存：剧本、任务库都不写，也不编译 —— 指去横幅上的按钮 */
  if (dlg.conv) return previewSave();
  if (dlg.path){ if (!await saveDlg()) return false; }
  else if (dlg.dirty){ toast(t('save_nofile'), 'bad'); return false; }
  if (Q.dirty){
    const why = await saveQuests(false);
    toast(why ? t('dlg_q_fail') + why : Q.said ? qt(Q.said) : t('saved_ok'), why ? 'bad' : 'ok');
    if (why) return false;
    loadKinds().then(settleWaiting);
  }
  /* 不等编译跑完就回来：保存 = 写盘，写完顶栏的「保存」就能再点；编译中又存一次，buildNow 跑完补编一次（等编译的话，编译没跑完时
     点保存会被吞掉）。编译的结果由 buildNow 自己说（toast、底栏的编译小牌） */
  buildNow();
  return true;
}
function settleWaiting(){
  const doc = dlg.doc; if (!doc) return;
  const moved = (doc.triggers || []).filter(tr => tr?._pv && settlePv(tr, kindOf(questOf(tr)), kindOf));
  if (moved.length) toast(t('tr_pv_moved', moved.length), '');
}
export async function saveDlg(force = false){
  document.activeElement?.blur?.();
  if (dlg.conv) return previewSave();   /* 章节页存盘也走这里（chap.svelte.js），4.1.6 的预览照样不写 */
  if (!dlg.doc) return false;
  /* 上一次存盘请求还在路上（连按 Ctrl+S、Ctrl+S 之后马上点顶栏保存）：这一下不发，当场说一声 */
  if (dlg.saving){ toast(t('save_busy'), ''); return false; }
  if (!dlg.path){ toast(t('save_nofile'), 'bad'); return false; }
  if (!dlg.dirty && !force){ if (!Q.dirty) toast(t('saved')); return true; }
  if (/\.dlg\.demo$/i.test(dlg.path) && !await demoTarget()) return false;
  const snap = dlg.snap, doc = dlg.doc, path = dlg.path, head = headSnap(doc);
  const url = '/api/dlg?path=' + encodeURIComponent(path) + (dlg.stamp != null ? '&stamp=' + encodeURIComponent(dlg.stamp) : '')
    + (dlg.root != null ? '&root=' + encodeURIComponent(dlg.root) : '') + (force ? '&force=true' : '');
  dlg.saving = true;
  try {
    const d = await post(url, docJson(doc));
    if (dlg.doc !== doc || dlg.path !== path) return false;
    const clean = dlg.snap === snap;
    adoptAliases(doc, d, head);
    dlg.stamp = d.stamp ?? dlg.stamp; dlg.saved = clean ? dlg.snap : snap;
    if (dlg.dirty || !Q.dirty) toast(t(dlg.dirty ? 'q_dirty' : 'saved_ok'), dlg.dirty ? '' : 'ok');
    if (d.addon) toast(t('addon_added', d.addon), '', 8000);
    linksRescan();
    return true;
  } catch (e){
    dlg.saving = false;
    return await saveFailed(String(e.message || ''));
  } finally { dlg.saving = false; }
}
/* 4.1.6 的预览点了「保存」：什么都不写，说清楚要点横幅上的哪个按钮。有 5.0 做不到的写法时按钮是灰的、点不了：
   别叫作者去点它，说转不了、原因在横幅上 */
function previewSave(){
  if (!dlg.conv.rep.ok){ toast(t('cv_ro_save_no'), 'bad'); return false; }
  toast(t('cv_ro_save', t(dlg.conv.kind === 'import' ? 'cv_imp_go' : 'cv_go')), 'bad');
  return false;
}
async function demoTarget(){
  const real = dlg.path.replace(/\.demo$/i, '');
  if (!await confirmBox(t('demo_save', real), {danger:false})) return false;
  let existing = null;
  try { existing = await api('/api/dlg?path=' + encodeURIComponent(real)); }
  catch (e){ if (e.status !== 404){ toast(t('save_fail') + ' ' + e.message, 'bad'); return false; } }
  if (existing){
    if (existing.root !== dlg.root){ toast(t('save_fail') + ' workspace_changed', 'bad'); return false; }
    if (!await confirmBox(t('dlg_stale'))) return false;
  }
  dlg.path = real; dlg.stamp = existing?.stamp ?? null;
  return true;
}
async function saveFailed(msg){
  if (/"stale"/.test(msg) && dlg.stamp != null) return await confirmBox(t('dlg_stale')) && await saveDlg(true);
  if (/bad_text/.test(msg)){ let w = []; try { w = JSON.parse(msg).where || []; } catch (x) {}
    toast(t('bad_text_save', w.map(badWhere).join(t('list_sep'))), 'bad'); dlg.sheet = {kind:'issues', i:-1}; return false; }
  if (/unsafe_source/.test(msg)){ toast(t('unsafe_source'), 'bad'); return false; }
  if (/addon_no/.test(msg)){ let n = ''; try { n = JSON.parse(msg).name || ''; } catch (x) {} toast(t('addon_no', n), 'bad', 8000); return false; }
  toast(t('save_fail') + ' ' + msg, 'bad'); return false;
}
const badWhere = w => String(w).replace(/\s*\{(\w+)\}/g, (_, k) => t('why_' + k));
