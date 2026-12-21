import type {AttributeSpec,TypedValue} from "@/components/system/dynamic-attribute-fields";
const supported=new Set<AttributeSpec['type']>(['text','integer','decimal','boolean','date','datetime','url','single','multi','measurement','dimensions','range','file']);
const uiType:Record<string,AttributeSpec['type']>={number:'decimal',text:'text',integer:'integer',decimal:'decimal',boolean:'boolean',date:'date',datetime:'datetime',url:'url',single_choice:'single',multi_choice:'multi','string[]':'multi',measurement:'measurement',dimensions:'dimensions',range:'range'};
type Definition={id:string;label:string;dataType:string;unit:string|null;isRequired:boolean;allowedValues:string[]|null;validation:Record<string,unknown>|null};
export function attributeSpec(definition:Definition):AttributeSpec{
 const raw=definition.validation?.typed;
 const typed=raw&&typeof raw==='object'&&!Array.isArray(raw)?raw as Record<string,unknown>:null;
 const type=uiType[String(typed?.type??definition.dataType)]??'text';
 const list=(value:unknown)=>Array.isArray(value)&&value.every(v=>typeof v==='string')?value as string[]:undefined;
 const options=list(typed?.options)??definition.allowedValues??undefined;
 const unsupported=Boolean(typed&&(typed.version!==1||!uiType[String(typed.type)]||!supported.has(type)));
 return {id:definition.id,label:definition.label,type,required:definition.isRequired,options,allowCustom:typed?.allowCustom===true,components:list(typed?.components),units:list(typed?.units)??(definition.unit?[definition.unit]:undefined),minimum:typeof typed?.minimum==='number'?typed.minimum:undefined,maximum:typeof typed?.maximum==='number'?typed.maximum:undefined,readOnly:unsupported,description:unsupported?'This definition requires a supported metadata version before editing.':undefined};
}
/** Human-readable draft preview only. Structured payloads retain their separate components. */
export function attributeCaption(value:TypedValue):string{
 if(value===null)return '';
 if(Array.isArray(value))return value.join(', ');
 if(typeof value==='object')return `${value.value??(value.min!=null||value.max!=null?`${value.min??''}–${value.max??''}`:[value.length,value.width,value.height].filter(v=>v!=null).join(' × '))} ${value.unit}`.trim();
 return String(value);
}
export function attributePayload(spec:AttributeSpec,value:TypedValue):unknown{
 if(value===null||value==='')return null;
 if(spec.type==='integer'||spec.type==='decimal'){
  if(typeof value!=='string'||!/^[-+]?(?:\d+(?:\.\d*)?|\.\d+)$/.test(value))throw new Error(`${spec.label}: enter a valid decimal number.`);
  // The API parses decimal text and persists a JSON decimal; avoid JS floating-point rounding.
  return value;
 }
 if(spec.type==='measurement'||spec.type==='dimensions'||spec.type==='range'){
  if(typeof value!=='object'||Array.isArray(value))throw new Error(`${spec.label}: enter separate numeric components and a unit.`);
  return Object.fromEntries(Object.entries(value).map(([key,component])=>{
   if(key==='unit')return [key,component];
   if(component==null||component===''||!/^[-+]?(?:\d+(?:\.\d*)?|\.\d+)$/.test(String(component)))throw new Error(`${spec.label}: complete each measurement component with decimal notation.`);
   return [key,String(component)];
  }));
 }
 return value;
}
export function attributeInputValue(spec:AttributeSpec,value:unknown):TypedValue{
 if(value==null)return null;
 if(spec.type==='boolean')return typeof value==='boolean'?value:null;
 if(spec.type==='multi')return Array.isArray(value)&&value.every(v=>typeof v==='string')?value:null;
 if(['measurement','dimensions','range'].includes(spec.type)){
  if(typeof value!=='object'||Array.isArray(value)||typeof (value as {unit?:unknown}).unit!=='string')return null;
  return Object.fromEntries(Object.entries(value).map(([k,v])=>[k,String(v)])) as TypedValue;
 }
 return typeof value==='string'||typeof value==='number'?String(value):null;
}

/** CSV mapping is explicit: unit-bearing values use JSON, never guessed from model text. */
export function importedAttributeValue(definition:Definition,raw:string):unknown{
 const spec=attributeSpec(definition);
 if(spec.readOnly)throw new Error(`${definition.label}: unsupported attribute metadata.`);
 if(['measurement','dimensions','range'].includes(spec.type)){
  // Preserve numeric token text before JSON.parse can round it. Quoted strings are
  // matched first and remain unchanged; the API persists validated decimal numbers.
  let parsed:unknown;try{if(raw.length>20000)throw new Error('too long');parsed=JSON.parse(raw.replace(/"(?:\\.|[^"\\])*"|-?(?:0|[1-9]\d*)(?:\.\d+)?(?:[eE][+-]?\d+)?/g,token=>token.startsWith('"')?token:JSON.stringify(token)))}catch{throw new Error(`${definition.label}: use a JSON object with separate numeric components and unit.`)}
  const input=attributeInputValue(spec,parsed);if(input===null)throw new Error(`${definition.label}: provide a structured value and explicit unit.`);
  return attributePayload(spec,input);
 }
 if(spec.type==='boolean'){
  const value=raw.trim().toLocaleLowerCase();if(value==='true'||value==='yes')return true;if(value==='false'||value==='no')return false;
  throw new Error(`${definition.label}: use true/false or yes/no.`);
 }
 if(spec.type==='multi'){
  const parsed:unknown=raw.trim().startsWith('[')?JSON.parse(raw):raw.split(',').map(value=>value.trim()).filter(Boolean);
  const input=attributeInputValue(spec,parsed);if(input===null)throw new Error(`${definition.label}: use an array of actual choices.`);return attributePayload(spec,input);
 }
 return attributePayload(spec,raw);
}
