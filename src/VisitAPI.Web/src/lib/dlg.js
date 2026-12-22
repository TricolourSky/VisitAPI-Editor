import { trigText, aliasOf, aliasKeep, hasNode, putNode } from './trig.js';
export const RESERVED=["@close","@leave","@trade","@quests","@services","@start","@visit"];
export const isReserved=t=>RESERVED.includes(t)||t==="@tasks";
/* JS 对象自带的名字（Object.prototype 上那 12 个）：节点表是普通对象，这几个名字放不进去、跳到它也认不出。
   后台读剧本时有这种节点名的整份只能看（ScriptRead.JsNames，同一张表） */
export const JS_NAMES=['__proto__','constructor','toString','hasOwnProperty','valueOf','isPrototypeOf','propertyIsEnumerable','toLocaleString',
  '__defineGetter__','__defineSetter__','__lookupGetter__','__lookupSetter__'];
/* 节点名挡在哪：编译器收任何不含 > 的名字（中文照样能用），这里挡的是在别处会读坏的。返回挡住的原因（dialogue/copy.js 的文案键），'' = 能用。
   空白（全角、换行也算：文件头按空白切词，选项、触发点按空格切）、> # = "（节点头到 > 为止；# 起是注释；.loc 的键在第一个 = 处切开；
   成对的引号算一个词）、开头 @（内置去向）、开头「24 位十六进制 + 冒号」（跨剧本）、正好叫 trigger（.loc 的 trigger.N 是触发点提示语）、
   JS 对象自带的名字、正好叫 once / always / ifitems（编译器从行尾先把它们当记号吃掉，`-> once` 就断了）、带「(数,数,数)」（被当成坐标读走）。
   别的指令词（bg / if / set…）跟在 -> 后面照样是节点名；开头 ~ 不用挡（ScriptSave.ParkKeep）。local = false：跨剧本冒号后那一截不查
   once 这几个词和括号（`-> 商人id:once` 整个是一个词）。正则照 .NET 的口径：坐标数字用 \p{Nd} + /u，空白多挡 U+0085，其余符号只认 ASCII */
export const FLAG_WORDS=['once','always','ifitems'];
const XYZ=/\(\s*-?[\p{Nd}.]+\s*,\s*-?[\p{Nd}.]+\s*,\s*-?[\p{Nd}.]+\s*\)/u;   /* 同编译器 DlgParser.PositionPart（.NET 的 \d = \p{Nd}） */
export function nameWhy(s, local=true){
  s=String(s??'');
  if(s===''||/[\s\u0085]/.test(s))return 'name_space';   /* \u0085：C# 算空白，JS 的 \s 不算 */
  if(/[>#="]/.test(s))return 'name_char';
  if(s.startsWith('@'))return 'name_at';
  if(/^[0-9a-f]{24}:/i.test(s))return 'name_ext';
  if(s==='trigger')return 'nameTrigger';
  if(JS_NAMES.includes(s))return 'name_js';
  if(local&&FLAG_WORDS.includes(s))return 'name_flag';
  if(local&&XYZ.test(s))return 'name_xyz';
  return '';
}
export const okName=s=>!nameWhy(s);
/* -> 商人id:节点：跨剧本跳转（对齐编译器 DlgDocument.TryCrossScript）。只认格式，那家剧本在不在另外查。冒号后面是一个节点名，
   和新建 / 改名同一个判法，只是不查 once 这几个词和括号（见上） */
export const isExt=t=>/^[0-9a-f]{24}:/i.test(t||'')&&!nameWhy(String(t).slice(25),false);
export const LANGS=["ch","cz","en","es","es-mx","fr","ge","hu","it","jp","kr","pl","po","ro","ru","sk","tu"];
export const qids=q=>String(q||"").split(/\s+/).filter(Boolean);
/* 台词出现时前面已经有几条旁白；没有台词的节点，旁白全在前面 */
export const npcAt=n=>(n.npcAt==null||n.npcAt>n.narr.length)?n.narr.length:n.npcAt;
export const dlgNumber=s=>/^[+-]?(?:\d+(?:\.\d*)?|\.\d+)(?:[eE][+-]?\d+)?$/.test(String(s).trim())&&Number.isFinite(Number(s))&&Math.abs(Number(s))<=3.4028234663852886e38;
export const esc = s => String(s ?? '').replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');

export function fromServer(d){
  const doc={...d,nodes:{},order:[],first:d.first??null,actor:d.actor??null,scene:d.scene??null,tab:d.tab??null,tabS:d.tabS||[],when:d.when||[],
    warn:d.warn||[],locked:d.locked||[]};
  for(const n of d.nodes||[]){if(!hasNode(doc,n.name))doc.order.push(n.name);putNode(doc.nodes,n.name,n);}
  doc.trigTr=(d.triggers||[]).map((_,i)=>d.trigTr?.[i]||null);
  const al=aliasOf(doc);
  (doc.triggers||[]).forEach(t=>{if(t){t.fail??="";t.c0=trigText(t,aliasKeep(al,t.raw));}});
  return doc;
}
