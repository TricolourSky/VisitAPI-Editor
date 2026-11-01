/* ══════════════════════════════════════════════════════════════════
   滑出任务面板（SORA 10-26：写对话时新建 / 改任务不用切页面）
   对话页挑任务的菜单里点「＋ 新建任务」、或者点选项上的任务标签，右边滑出这块面板：
   任务卡（描述 / 接取 / 目标 / 交付 / 奖励）、章节（放进哪一章、第几步）、用到它的对话。
   跑在 index.html、quest.js、chapter.js 之后，直接用它们的全局：
   T / TF / esc / $ / hide / say / render / refresh / page / lang / doc / cur / beat / N / npcAt / focusNode / qids / markDirty / dirty
   QD / qcur / qpane / qlang / questLoad / qsnap / qdirty / qtouch / qname / qtext / qsetText / qsetLocSync / qtrader / qmap / qMenu
   qAdd / qRowMenu / goalRow / rewCard / tempty / necToggle / askDesc / setWhen / setTrader / qafter / qafterName / qtimedIn
   dig / put / del / chapters / subConds / chaptersOf / addSub / normFin / unlinkCondition / dropLoc / condKeys / createQuest

   ── 规矩 ──
   面板改的就是内存里那份 QD / doc，和任务页、章节页同一份：右上角「保存」一起存盘（先对话后任务库）。
   新建 = 当场建好、当场挂到选项上（选项行马上看得见标签），面板再滑出来接着写。
   「取消」把这次面板里的改动全退回去（新建的：对话里挂它的地方放回打开前的样子——替换式挑任务顶掉的原任务也回来）；「确定」只是收起，改动留着等「保存」。
   面板只跟它打开时的那份对话走：换了文件（打开另一份 .dlg）就照「确定」收起，不拿旧面板去动新文件。章节任务没有「章节」页签（章节不能进章节）。
   面板放不下的（接取条件、接任务时给的东西、失败、邮件、属性）走「展开成整页」：切到任务页，右下角留一颗「← 回到对话」。
   ══════════════════════════════════════════════════════════════════ */

Object.assign(I18N.zh,{
  dw_new:"＋ 新建任务（在右边写，不离开对话）",dw_gone:"任务库里没有这个任务（可能是别的模组的），没法在这里改",
  dw_tag_new:"新建",dw_tag_edit:"编辑",dw_unsaved:"未存盘",dw_saved:"已存盘",dw_linked:"已挂 {0}",
  dw_full:"展开成整页",dw_full_d:"面板放不下的（接取条件、邮件、失败、属性）去任务页改",dw_close:"关闭",
  dw_name_ph:"任务名，比如：修好电台",dw_desc_ph:"任务书上那段话",
  dw_m_trader:"商人",dw_m_map:"地点",dw_m_chap:"章节",dw_m_refs:"用到",
  dw_no_chap:"不在章节里",dw_step:"{0} · 第 {1} 步",dw_refs_n:"{0} 个选项",
  dw_t_card:"任务卡",dw_t_chap:"章节",dw_t_refs:"用到它的对话",
  dw_s_desc:"描述",dw_s_acc:"接取",dw_s_obj:"目标",dw_s_fin:"交付",dw_s_rew:"奖励",
  dw_w_manual:"在对话里接",dw_w_after:"上一步完成后自动接",dw_w_auto:"自动接",
  dw_w_manual_d:"玩家在对话里接（选项上挂「接取」）。",dw_w_after_d:"「{0}」完成后自动接下。",dw_w_after_x:"接在「{0}」之后，那条完成就自动接下。",
  dw_w_auto_d:"能接的时候自动接下，不用在对话里接。",dw_w_timed:"这条是「定时联系」，去整页的章节里改。",dw_w_first:"它是章节第一步，没有「上一步」。",
  dw_f_back:"回来找商人交",dw_f_auto:"达成即自动交",dw_dlg:"只在对话里接 / 交",dw_dlg_d:"任务列表里的按钮变成「去找商人」，接和交只走对话。",
  dw_c_none:"不进章节",dw_c_new:"＋ 新建章节",dw_c_name:"章节名",dw_c_at:"第 {0} 步 · {1}",dw_c_after:"接在「{0}」之后",dw_c_head:"章节的第一步",
  dw_c_before:"，「{0}」之前",dw_c_last:"（最后一步）",dw_c_hint:"点哪一步，这个任务就接在它后面",dw_c_first:"放到章节最前面",
  dw_c_me:"本任务",dw_c_fin:"终章",dw_c_up:"往前挪一步",dw_c_down:"往后挪一步",dw_c_out:"这个任务不在任何章节里。点上面的章节把它放进去。",
  dw_is_chap:"这条是章节（章节不能进章节）",
  dw_r_none:"这份对话里还没有选项用到它。",
  dw_ok:"确定",dw_cancel:"取消",dw_foot:"改动先记在编辑器里，按右上角「保存」跟对话一起存盘",dw_back:"← 回到对话",
});
Object.assign(I18N.en,{
  dw_new:"+ New quest (write it on the right, stay in the dialogue)",dw_gone:"This quest isn't in the quest library (another mod's?), so it can't be edited here",
  dw_tag_new:"New",dw_tag_edit:"Edit",dw_unsaved:"Not saved",dw_saved:"Saved",dw_linked:"{0} linked",
  dw_full:"Open as full page",dw_full_d:"What the panel can't hold (start conditions, mails, failure, properties) is on the quest page",dw_close:"Close",
  dw_name_ph:"Quest name, e.g. Fix the radio",dw_desc_ph:"The text on the task sheet",
  dw_m_trader:"Trader",dw_m_map:"Location",dw_m_chap:"Chapter",dw_m_refs:"Used by",
  dw_no_chap:"Not in a chapter",dw_step:"{0} · step {1}",dw_refs_n:"{0} option(s)",
  dw_t_card:"Quest card",dw_t_chap:"Chapter",dw_t_refs:"Used in dialogue",
  dw_s_desc:"Description",dw_s_acc:"Accept",dw_s_obj:"Objectives",dw_s_fin:"Hand-in",dw_s_rew:"Rewards",
  dw_w_manual:"Accept in dialogue",dw_w_after:"Auto-accept after previous step",dw_w_auto:"Auto-accept",
  dw_w_manual_d:"The player accepts it in dialogue (an option with Accept).",dw_w_after_d:"Accepted automatically once “{0}” is done.",dw_w_after_x:"Starts after “{0}” — accepted automatically once that is done.",
  dw_w_auto_d:"Accepted automatically as soon as it is available.",dw_w_timed:"This one is a timed contact — change it in the chapter on the full page.",dw_w_first:"It is the chapter's first step, so there is no previous step.",
  dw_f_back:"Hand in at the trader",dw_f_auto:"Auto-complete when done",dw_dlg:"Accept / hand in via dialogue only",dw_dlg_d:"The task list button becomes “Visit trader”; accepting and handing in go through dialogue only.",
  dw_c_none:"No chapter",dw_c_new:"+ New chapter",dw_c_name:"Chapter name",dw_c_at:"Step {0} · {1}",dw_c_after:"after “{0}”",dw_c_head:"the chapter's first step",
  dw_c_before:", before “{0}”",dw_c_last:" (last step)",dw_c_hint:"Click a step to put this quest right after it",dw_c_first:"Put it first in the chapter",
  dw_c_me:"This quest",dw_c_fin:"Ending",dw_c_up:"Move up one step",dw_c_down:"Move down one step",dw_c_out:"This quest isn't in any chapter. Pick a chapter above to put it in.",
  dw_is_chap:"This quest is a chapter (chapters can't go inside chapters)",
  dw_r_none:"No option in this dialogue uses it yet.",
  dw_ok:"Done",dw_cancel:"Cancel",dw_foot:"Changes are kept in the editor; Save (top right) writes them with the dialogue",dw_back:"← Back to dialogue",
});

let DW=null;      /* 面板开着时：{id, mode:"new"|"edit", snap:打开那一刻的任务库快照, tab} */
let dwBack=null;  /* 「展开成整页」之后，「← 回到对话」要回到的那一屏 */
const dwq=()=>DW&&QD?.ok?QD.quests[DW.id]||null:null;
/* 外壳挂在 body 上、不进 #main：render() 每次整页重画 #main，面板得留着 */
function dwShell(){
  let el=$("dw");
  if(!el){el=document.createElement("aside");el.id="dw";el.className="dw";document.body.appendChild(el);}
  return el;}

/* ── 打开 / 收起 ── */
/* 新建：当场建好、挂到选项上，再滑出面板。act = 这个选项拿它做什么（accept / complete / gate …），只用来挑「接取」的默认档：
   选项「接取」它 = 在对话里接；别的（交付 / 门控 / 改状态）多半是接在上一步之后自动接下的 */
async function drawerNew(pick,act){
  if(!QD)await questLoad();
  if(!QD?.ok)return say(T("m_qid_nodb"));
  const snap=qsnap(), links=dwLinks(), ch=dwGuessChap(), id=createQuest(ch?QD.owner[ch]:dwGuessFile(),doc.trader||"");
  const q=QD.quests[id];
  if(ch)dwPlace(q,ch,dwLastStep(ch,id));
  if(act!=="accept")setWhen(q,ch&&dwPrev(q,ch)?"after":"auto",ch?dwPrev(q,ch):"");
  pick(id); hide();
  DW={id,mode:"new",snap,links,tab:"card",doc}; qcur=id; dwRender(); markDirty(dirty);
  const nm=$("dw").querySelector("[data-dwname]");
  if(nm){nm.focus();getSelection().selectAllChildren(nm);}}
async function drawerEdit(id){
  if(!QD)await questLoad();
  if(!QD?.ok||!QD.quests[id])return say(T("dw_gone"));
  if(DW?.id!==id)DW={id,mode:"edit",snap:qsnap(),tab:"card",doc};
  qcur=id; hide(); dwRender();}
/* 确定：只是收起，改动留着等「保存」 */
function dwDone(){DW=null;dwRender();refresh();}
/* 取消：任务库退回打开那一刻（新建的任务、章节里的位置、文案一起退）；新建的再把对话里挂它的地方摘掉 */
function dwCancel(){
  if(!DW)return;
  const [q,l,o]=JSON.parse(DW.snap);
  if(DW.mode==="new")dwUnref(DW.id,DW.links);
  QD.quests=q; QD.locales=l; QD.owner=o;
  DW=null; qtouch(); render();}
/* 展开成整页：面板照「确定」收起，切到任务页的任务卡 */
function dwFull(){const id=DW.id;dwBack={node:cur};DW=null;qcur=id;qpane="card";page="quest";render();}
/* 新建前记下对话里每个选项挂的任务（接 / 交 / 上交 / 门控 / 改状态）和页头 tab:。
   取消时只把现在挂着新任务的地方放回那时的样子：替换式挑任务（任务行 ⋮ / 门控行 / setstatus / handover 多改单）会把原任务顶掉，光「摘」放不回去 */
const DW_LINK=["act","extraActs","gate","gate2","setst"];
function dwLinks(){
  const opts={};
  for(const [n,nd] of Object.entries(doc.nodes))(nd.opts||[]).forEach((o,i)=>{const s={};for(const k of DW_LINK)if(Object.hasOwn(o,k))s[k]=JSON.stringify(o[k]);opts[n+"#"+i]=s;});
  return {opts,tab:doc.tab??null};}
/* 新建的那条被取消：对话里指着它的地方放回打开前的样子（links）；面板开着时才加的选项没有「以前」，只摘它；
   触发点（accept / finish / fail / if）和页头 tab: 也可能在面板开着时挂上它，一并摘 */
function dwUnref(id,links){
  const uses=a=>!!a&&qids(a.q).includes(id);
  for(const [n,nd] of Object.entries(doc.nodes))(nd.opts||[]).forEach((o,i)=>{
    if(![o.act,...(o.extraActs||[]),o.gate,o.gate2,o.setst].some(uses))return;
    const was=links?.opts[n+"#"+i];
    if(was){for(const k of DW_LINK){if(Object.hasOwn(was,k))o[k]=JSON.parse(was[k]);else delete o[k];}return;}
    const acts=[o.act,...(o.extraActs||[])].filter(Boolean).filter(a=>{const l=qids(a.q).filter(x=>x!==id);a.q=l.join(" ");return l.length;});
    o.act=acts.shift()||null; if(o.extraActs)o.extraActs=acts;
    if(o.gate2?.q===id)o.gate2=null;
    if(o.gate?.q===id){o.gate=o.gate2||null;o.gate2=null;}
    if(o.setst?.q===id)o.setst=null;});
  if(doc.tab===id)doc.tab=links?.tab??null;
  (doc.triggers||[]).forEach((l,i)=>{if(!l.includes(id))return;const t=trigParse(l);if(!t)return;
    for(const k of ["accept","finish","fail"])if(t[k]===id)t[k]="";
    if(String(t.gate).split("=")[0]===id)t.gate="";
    doc.triggers[i]=trigLine(t);});
  TRIG=triggerEntries();}

/* ── 章节里的位置 ──
   章节 = 标了 visitapi.chapter 的任务，子任务 = 它目标里的「完成任务」，按顺序就是第几步（chapter.js / step.js 同一套）。 */
const dwChap=id=>chaptersOf(id)[0]||null;
const dwSteps=c=>subConds(QD.quests[c]).map(x=>x.target);
const dwPrev=(q,c)=>{const s=dwSteps(c),k=s.indexOf(q._id);return k>0?s[k-1]:"";};
const dwLastStep=(c,except)=>dwSteps(c).filter(t=>t!==except).at(-1)||"";
/* 新任务默认放哪一章：这一屏选项上挂着的任务所在的章里，排得最靠后的那一章（根节点各章都挂，作者手上写的多半是最新那章）；
   没有就放这位商人排在最后的那一章；再没有就不放 */
function dwGuessChap(){
  const mine=chapters().filter(c=>QD.quests[c].traderId===doc.trader), seen=new Set();
  for(const o of N()?.opts||[])for(const a of [o.act,...(o.extraActs||[]),o.gate,o.gate2,o.setst].filter(Boolean))
    for(const id of qids(a.q))for(const c of chaptersOf(id))seen.add(c);
  return mine.filter(c=>seen.has(c)).at(-1)||mine.at(-1)||null;}
/* 不进章节时写进哪份任务文件：这位商人的任务最多的那份 */
function dwGuessFile(){
  const n={};
  for(const [id,q] of Object.entries(QD.quests))if(q.traderId===doc.trader&&QD.owner[id])n[QD.owner[id]]=(n[QD.owner[id]]||0)+1;
  return Object.keys(n).sort((a,b)=>n[b]-n[a])[0]||Object.values(QD.owner)[0]||(QD.files||[])[0]||"quests.json";}
/* 「接在…之后」里把 from 换成 to（to 空 = 摘掉，摘空了退回自动接）；写成一组的（1.3.4）也照顾到 */
function dwRepoint(s,from,to){
  const v=dig(s,"visitapi.startAfter");
  if(Array.isArray(v)){if(!v.includes(from))return;
    const l=[...new Set(v.map(x=>x===from?to:x).filter(Boolean))];
    if(l.length)put(s,"visitapi.startAfter",l);else setWhen(s,"auto");return;}
  if(v===from)setWhen(s,to?"after":"auto",to);}
/* 放进章节 c、接在 after 那一步后面（after 空 = 第一步；c 空 = 不进章节）。链不能断：
   原来接在它后面的改接到它原来的上一步；新位置后面那一步要是接在 after 之后，改接到它；
   它自己是「上一步完成后自动接」的就跟着换成新的上一步。
   终章：插在终章后面，标记挪到它身上（照 step.js）；只有一个终章的章节（一条线），终章永远跟着最后一步走——
   终章那步被挪走 / 移出章节，标记交给新的最后一步。好几个终章的（分支结局）不替作者动 */
const dwOneEnd=C=>{const s=subConds(C),f=s.filter(x=>x.isFinisher);return f.length===1&&s.at(-1)===f[0]?f[0]:null;};
/* 被挪的任务自己「接在 was 之后」：换成新的上一步 to（移出章节 c 为空 → 退回手动）。
   写成一组的（1.3.4「任一成功就开」）只换组里那一项，别把整组写成单条（dwRepoint 给兄弟任务做的那层保护，这里给它自己） */
function dwFollow(q,was,to,c){
  const v=dig(q,"visitapi.startAfter");
  if(Array.isArray(v)&&v.length>1){dwRepoint(q,was,to);return;}
  setWhen(q,!c?"manual":to?"after":"auto",to);}
function dwPlace(q,c,after){
  const id=q._id, from=dwChap(id), was=from?dwPrev(q,from):"", follow=!!from&&!!was&&qafterL(q).includes(was);
  if(from){
    for(const t of dwSteps(from))if(t!==id&&QD.quests[t])dwRepoint(QD.quests[t],id,was);
    if(from!==c){const C=QD.quests[from],L=C.conditions.AvailableForFinish,row=L.find(x=>x.conditionType==="Quest"&&x.target===id),end=dwOneEnd(C)===row;
      L.splice(L.indexOf(row),1);unlinkCondition(C,row.id);dropLoc(condKeys([row]));
      if(end&&subConds(C).length)subConds(C).at(-1).isFinisher=true;
      normFin(C);}}
  if(!c){if(follow)dwFollow(q,was,"",null);return;}
  const C=QD.quests[c];
  /* 章节任务 / 挂自己：addSub 拒绝并提示，目标表一个字不动（以前 row 取不到还照样 splice：删掉最后一条、塞进 undefined，之后每次重画都抛） */
  if(!subConds(C).some(x=>x.target===id)&&!addSub(id,C))return;
  const L=C.conditions.AvailableForFinish, row=L.find(x=>x.conditionType==="Quest"&&x.target===id), end=dwOneEnd(C)===row;
  L.splice(L.indexOf(row),1);
  const at=after?L.findIndex(x=>x.conditionType==="Quest"&&x.target===after):-1, head=L.findIndex(x=>x.conditionType==="Quest");
  L.splice(at>=0?at+1:head<0?L.length:head,0,row);
  if(at>=0&&L[at].isFinisher){L[at].isFinisher=false;row.isFinisher=true;}
  else if(end&&subConds(C).at(-1)!==row){row.isFinisher=false;subConds(C).at(-1).isFinisher=true;}
  else if(subConds(C).length===1)row.isFinisher=true;      /* 新章节的第一步先当终章，往后接的步骤照上面那条把标记接过去 */
  normFin(C);
  const s=dwSteps(c), next=s[s.indexOf(id)+1];
  if(after&&next&&QD.quests[next])dwRepoint(QD.quests[next],after,id);
  if(follow)dwFollow(q,was,dwPrev(q,c),c);}
/* 接取方式：和章节页 whenMenu 同一套判法 */
const dwWhen=(q,c)=>qafter(q)?"after":dig(q,"visitapi.autoStart")===true?"auto":c&&qtimedIn(q,QD.quests[c])?"timed":"manual";
/* 指向同章兄弟的定时前置（「定时联系」）：切到别的接法时一并摘掉（章节页 whenMenu.dropTimed 同一口径），
   不然芯片永远显示「定时联系」、三颗按钮一颗都切不动 */
function dwDropTimed(q,c){
  if(!c)return;
  const sb=new Set(dwSteps(c)),L=q.conditions?.AvailableForStart||[];
  for(let i=L.length;i--;)if(L[i].conditionType==="Quest"&&+L[i].availableAfter>0&&sb.has(L[i].target))L.splice(i,1);}
/* 文案写当前语言；别的语言还是新建时那句占位（或者空着）就一起改，别给别的语言的玩家留「新任务」 */
function dwText(q,f,v){
  const k=q[f]||`${q._id} ${f}`, old=(QD.locales[qlang]||{})[k];
  qsetText(q,f,v);
  for(const [l,L] of Object.entries(QD.locales))if(l!==qlang&&(!Object.hasOwn(L,k)||L[k]===old))L[k]=v;}
/* 这份对话里用到它的选项：接 / 交 / 上交 / 门控 / 改状态 */
const DW_ACT={accept:"a_accept",complete:"a_complete",handover:"a_handover"};
function dwRefs(id){
  const out=[];
  for(const [n,nd] of Object.entries(doc.nodes||{}))(nd.opts||[]).forEach((o,i)=>{
    for(const a of [o.act,...(o.extraActs||[])].filter(Boolean))if(qids(a.q).includes(id))out.push({n,i,t:o.t,k:DW_ACT[a.kind]||"m_act"});
    for(const g of [o.gate,o.gate2].filter(Boolean))if(g.q===id)out.push({n,i,t:o.t,k:g.kind==="if"?"only_if":"unless"});
    if(o.setst?.q===id)out.push({n,i,t:o.t,k:"m_setst"});});
  return out;}

/* ── 画 ── */
const dwSec=(n,key,code,extra)=>`<div class="dwsec"><b>${n}</b><h5>${T(key)}</h5><s>${code}</s><i></i>${extra||""}</div>`;
const dwSeg=(attr,items,cur,off)=>`<div class="dwseg">${items.map(([v,key])=>
  `<button data-${attr}="${v}" aria-pressed="${cur===v}"${off&&off(v)?" disabled":""}>${T(key)}</button>`).join("")}</div>`;
function dwCardTab(q,c){
  const objs=q.conditions?.AvailableForFinish||[], rews=q.rewards?.Success||[], w=dwWhen(q,c), prev=c?dwPrev(q,c):"";
  const line=w==="timed"?T("dw_w_timed"):w==="after"?(qafter(q)===prev?TF("dw_w_after_d",qname(QD.quests[prev])):TF("dw_w_after_x",qafterName(q)))
    :T(w==="auto"?"dw_w_auto_d":"dw_w_manual_d");
  return `${dwSec("01","dw_s_desc","DESCRIPTION")}
    <div class="dwtxt" contenteditable="plaintext-only" data-dwdesc data-ph="${esc(T("dw_desc_ph"))}">${esc(qtext(q,"description"))}</div>
    ${dwSec("02","dw_s_acc","ACCEPT")}
    ${dwSeg("dwwhen",[["manual","dw_w_manual"],["after","dw_w_after"],["auto","dw_w_auto"]],w,v=>v==="after"&&!prev)}
    <div class="dwline">▸ ${esc(line)}${w!=="timed"&&c&&!prev?" "+esc(T("dw_w_first")):""}</div>
    ${dwSec("03","dw_s_obj",`OBJECTIVES · ${objs.length}`,`<button class="add" data-dwadd="obj">${T("q_add_obj")}</button>`)}
    ${objs.length?objs.map((x,i)=>goalRow(x,i,q)).join(""):tempty("q_e_obj",true)}
    ${dwSec("04","dw_s_fin","HANDOVER")}
    ${dwSeg("dwfin",[["0","dw_f_back"],["1","dw_f_auto"]],dig(q,"visitapi.autoFinish")===true?"1":"0")}
    <div class="dwseg"><button data-dwdlg aria-pressed="${dig(q,"visitapi.dialogOnly")===true}">${T("dw_dlg")}</button></div>
    <div class="dwline">▸ ${esc(T("dw_dlg_d"))}</div>
    ${dwSec("05","dw_s_rew",`REWARDS · ${rews.length}`,`<button class="add" data-dwadd="rew">${T("q_add_rew")}</button>`)}
    ${rews.length?`<div class="tcards">${rews.map((r,i)=>rewCard(r,i,"Success")).join("")}</div>`:tempty("q_e_rew")}`;}
function dwChapTab(q,c){
  const id=q._id, nm=t=>QD.quests[t]?qname(QD.quests[t]):String(t).slice(0,8)+"…";
  const chips=`<div class="dwchips">${chapters().filter(x=>x!==id).map(x=>`<button data-dwchap="${x}" aria-pressed="${x===c}">${esc(qname(QD.quests[x]))}<s>${subConds(QD.quests[x]).length}</s></button>`).join("")}
    <button data-dwchap="" aria-pressed="${!c}">${T("dw_c_none")}</button><button class="dwnewc" data-dwnewc>${T("dw_c_new")}</button></div>`;
  if(!c)return chips+`<div class="tempty">${T("dw_c_out")}</div>`;
  const C=QD.quests[c], rows=subConds(C), s=rows.map(x=>x.target), k=s.indexOf(id), fin=x=>x.isFinisher?`<em>${T("dw_c_fin")}</em>`:"";
  const where=(k>0?TF("dw_c_after",nm(s[k-1])):T("dw_c_head"))+(s[k+1]?TF("dw_c_before",nm(s[k+1])):T("dw_c_last"));
  return `${chips}
    <div class="dwfld"><k>CHAPTER · ${T("dw_c_name")}</k><span contenteditable="plaintext-only" data-dwchname>${esc(qname(C))}</span></div>
    <div class="dwplace"><b>${esc(TF("dw_c_at",k+1,where))}</b><i>${T("dw_c_hint")}</i></div>
    <ol class="dwsteps"><li><button class="dwfirst" data-dwafter="">${T("dw_c_first")}</button></li>
    ${rows.map((x,i)=>{const no=String(i+1).padStart(2,"0");
      return x.target===id?`<li class="me"><div><b>${no}</b><span>${esc(nm(x.target))}</span>${fin(x)}<em class="dwme">${T(DW.mode==="new"?"dw_tag_new":"dw_c_me")}</em>
          <button data-dwmv="-1" title="${esc(T("dw_c_up"))}"${i?"":" disabled"}>↑</button><button data-dwmv="1" title="${esc(T("dw_c_down"))}"${i<rows.length-1?"":" disabled"}>↓</button></div></li>`
        :`<li><button data-dwafter="${esc(x.target)}"><b>${no}</b><span>${esc(nm(x.target))}</span>${fin(x)}</button></li>`;}).join("")}</ol>`;}
const dwRefsTab=refs=>refs.length?refs.map(r=>`<button class="dwref" data-dwgo="${esc(r.n)}"><code>&lt;${esc(r.n)}&gt; #${r.i+1}</code><span>${esc(r.t||"")}</span><em>${T(r.k)}</em></button>`).join("")
  :`<div class="tempty">${T("dw_r_none")}</div>`;
/* 整块重画。render() 末尾也会叫它：离开对话页就收起（照「确定」），任务页上补那颗「← 回到对话」 */
function dwRender(){
  const el=dwShell(), q=dwq();
  dwBackChip();
  if(!q||page!=="dlg"||DW.doc!==doc){DW=null;el.classList.remove("on");el.innerHTML="";return;}   /* 换了文件：照「确定」收起，别拿旧面板去动新文件 */
  const chap=isChap(q);   /* 章节任务没有「章节」页签：章节不能进章节 */
  if(chap&&DW.tab==="chap")DW.tab="card";
  const c=dwChap(q._id), refs=dwRefs(q._id), k=c?dwSteps(c).indexOf(q._id):-1;
  const tab=(t,key,code)=>`<button role="tab" data-dwtab="${t}" aria-selected="${DW.tab===t}"><span>${T(key)}<s>${code}</s></span></button>`;
  el.innerHTML=`<div class="dwstripe"></div>
    <div class="dwhd">
      <div class="dwtop"><i>// QST · TASK DOSSIER</i><b class="dwtag">${T(DW.mode==="new"?"dw_tag_new":"dw_tag_edit")}</b>
        <span class="dwst${qdirty()?" hot":""}"><u></u><span data-dwst>${T(qdirty()?"dw_unsaved":"dw_saved")}</span> · ${esc(TF("dw_linked",refs.length))}</span>
        <span class="sp"></span><code>ID …${esc(q._id.slice(-6))}</code>
        <button class="dwbtn" data-dwfull title="${esc(T("dw_full_d"))}">${T("dw_full")}</button>
        <button class="dwbtn" data-dwok aria-label="${esc(T("dw_close"))}">✕</button></div>
      <div class="dwname"><span class="slab"></span><span class="dwnm" contenteditable="plaintext-only" data-dwname data-ph="${esc(T("dw_name_ph"))}">${esc(qname(q))}</span></div>
      <div class="dwmeta">
        <button data-dwtrader><k>TRADER · ${T("dw_m_trader")}</k>${esc(qtrader(q.traderId))}</button>
        <button data-dwmap><k>AREA · ${T("dw_m_map")}</k>${esc(qmap(q.location))}</button>
        ${chap?`<button disabled><k>CHAPTER · ${T("dw_m_chap")}</k>${esc(T("dw_is_chap"))}</button>`
          :`<button data-dwtab="chap"><k>CHAPTER · ${T("dw_m_chap")}</k>${esc(c?TF("dw_step",qname(QD.quests[c]),k+1):T("dw_no_chap"))}</button>`}
        <button data-dwtab="refs"><k>LINKS · ${T("dw_m_refs")}</k>${esc(TF("dw_refs_n",refs.length))}</button></div>
      <div class="dwtabs" role="tablist">${tab("card","dw_t_card","TASK")}${chap?"":tab("chap","dw_t_chap","CHAPTER")}${tab("refs","dw_t_refs","LINKS")}</div>
    </div>
    <div class="dwbody">${DW.tab==="chap"?dwChapTab(q,c):DW.tab==="refs"?dwRefsTab(refs):dwCardTab(q,c)}</div>
    <div class="dwwm">${DW.tab==="chap"?"CHAPTER":DW.tab==="refs"?"LINKS":"QUEST"}</div>
    <div class="dwft"><button class="dwok" data-dwok>${T("dw_ok")}</button><button class="dwbtn" data-dwcancel>${T("dw_cancel")}</button>
      <span class="sp"></span><span class="dwhint">${T("dw_foot")}</span></div>`;
  el.classList.add("on");
  dwWire(el,q,c);}
function dwWire(el,q,c){
  const on=(sel,fn)=>el.querySelectorAll(sel).forEach(b=>b.onclick=()=>fn(b));
  const redo=()=>{qtouch();dwRender();refresh();};
  const typed=()=>{qtouch();markDirty(dirty);         /* 打字时不整块重画（光标会跳），只刷顶上那个存盘状态 */
    el.querySelector(".dwst").classList.toggle("hot",qdirty());el.querySelector("[data-dwst]").textContent=T(qdirty()?"dw_unsaved":"dw_saved");};
  on("[data-dwok]",dwDone); on("[data-dwcancel]",dwCancel); on("[data-dwfull]",dwFull);
  on("[data-dwtab]",b=>{DW.tab=b.dataset.dwtab;dwRender();});
  const nm=el.querySelector("[data-dwname]");
  nm.oninput=()=>{dwText(q,"name",nm.textContent);q.QuestName=nm.textContent;typed();};
  nm.onblur=()=>refresh();                             /* 选项行上的任务标签写的是任务名 */
  const ds=el.querySelector("[data-dwdesc]");
  if(ds)ds.oninput=()=>{dwText(q,"description",ds.textContent);typed();};
  on("[data-dwtrader]",b=>qMenu(b,"q_m_newtrader",(QD.traders||[]).map(t=>({a:t.id,n:lang==="zh"?t.zh:t.en})),q.traderId,v=>{hide();setTrader(q,v);redo();}));
  on("[data-dwmap]",b=>qMenu(b,"q_m_map",(QD.maps||[]).map(m=>({a:m.id,n:lang==="zh"?m.zh:m.en})),q.location||"any",v=>{hide();q.location=v;redo();}));
  on("[data-dwwhen]",b=>{const v=b.dataset.dwwhen;dwDropTimed(q,c);setWhen(q,v,v==="after"?dwPrev(q,c):"");redo();});
  on("[data-dwfin]",b=>{if(b.dataset.dwfin==="1")put(q,"visitapi.autoFinish",true);else del(q,"visitapi.autoFinish");redo();});
  on("[data-dwdlg]",()=>{if(dig(q,"visitapi.dialogOnly")===true)del(q,"visitapi.dialogOnly");else put(q,"visitapi.dialogOnly",true);redo();});
  /* 目标 / 奖励：任务卡同一套行、同一套菜单（它们按 qcur 找任务，先指过来；改完它们自己 render，面板跟着重画） */
  on("[data-dwadd]",b=>{qcur=q._id;qAdd(b.dataset.dwadd,b);});
  on("[data-menu]",b=>{qcur=q._id;qRowMenu(b.dataset.menu,+b.dataset.i,b);});
  on("[data-nec]",b=>{qcur=q._id;necToggle(q,+b.dataset.nec,b);});
  on("[data-hdesc]",b=>{qcur=q._id;askDesc((q.conditions?.AvailableForFinish||[])[+b.dataset.hdesc]);});
  el.querySelectorAll("[data-lockey]").forEach(x=>x.oninput=()=>{qsetLocSync(x.dataset.lockey,x.textContent);typed();});
  /* 章节 */
  on("[data-dwchap]",b=>{const v=b.dataset.dwchap||null;if(v===c)return;dwPlace(q,v,v?dwLastStep(v,q._id):"");redo();});
  on("[data-dwnewc]",()=>{const id=createQuest(QD.owner[q._id],q.traderId),C=QD.quests[id];qcur=q._id;   /* 建章：和章节页「新建章节」同样落两种语言的章节名 */
    put(C,"visitapi.chapter",true);C.QuestName=T("ch_new_name");for(const L of ["ch","en"])(QD.locales[L] ??= {})[C.name]=T("ch_new_name");
    dwPlace(q,id,"");redo();});
  const cn=el.querySelector("[data-dwchname]");
  if(cn)cn.oninput=()=>{const C=QD.quests[c];dwText(C,"name",cn.textContent);C.QuestName=cn.textContent;typed();};   /* 和任务名一样同步别的语言的占位名 */
  on("[data-dwafter]",b=>{dwPlace(q,c,b.dataset.dwafter);redo();});
  on("[data-dwmv]",b=>{const s=dwSteps(c),k=s.indexOf(q._id),up=b.dataset.dwmv==="-1";
    if(up?k<1:k>=s.length-1)return;dwPlace(q,c,up?s[k-2]||"":s[k+1]);redo();});
  /* 用到它的对话：跳到那一屏，面板照「确定」收起 */
  on("[data-dwgo]",b=>{const n=b.dataset.dwgo;dwDone();if(!doc.nodes[n])return;cur=n;beat=npcAt(doc.nodes[cur]);refresh();focusNode(n);});}
/* 任务页上的「← 回到对话」：只在展开成整页之后、还停在任务页时出现 */
function dwBackChip(){
  if(page!=="quest")dwBack=null;
  let b=$("dwback");
  if(!dwBack){if(b)b.remove();return;}
  if(!b){b=document.createElement("button");b.id="dwback";b.className="dwback";document.body.appendChild(b);}
  b.textContent=T("dw_back");
  b.onclick=()=>{const n=dwBack.node;dwBack=null;page="dlg";render();
    if(doc.nodes[n]){cur=n;beat=npcAt(doc.nodes[cur]);refresh();focusNode(n);}};}
