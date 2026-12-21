"use client";
import {DynamicAttributeField,type TypedValue} from "@/components/system/dynamic-attribute-fields";
import {attributeInputValue,attributePayload,attributeSpec} from "@/services/attribute-contract";
import type {NeedOptions,Specification} from "@/services/haven-needs";

/** Adapts the existing comparison-string API to explicit typed authoring controls. */
export function HavenSpecificationValue({attribute,rule,onChange}:{attribute:NeedOptions['categories'][number]['attributes'][number];rule:Specification;onChange:(values:string[])=>void}){
 const spec={...attributeSpec({...attribute,isRequired:false,allowedValues:attribute.options}),required:false};
 const parse=(value:string|undefined):TypedValue=>{
  if(!value)return null;
  if(['measurement','dimensions','range','multi','boolean'].includes(spec.type)){
   try{return attributeInputValue(spec,JSON.parse(value));}catch{return null;}
  }
  return attributeInputValue(spec,value);
 };
 const encode=(value:TypedValue):string=>{const payload=attributePayload(spec,value);return payload==null?'':typeof payload==='string'?payload:JSON.stringify(payload)};
 const values=rule.values.length?rule.values:[''];
 return <div className="haven-specification-values">{values.map((raw,index)=><div key={index}>
  <DynamicAttributeField definition={{...spec,id:`${attribute.id}-${index}`,label:rule.operator==='accepted'?`${attribute.label} · accepted value ${index+1}`:attribute.label}} value={parse(raw)} legacy={parse(raw)===null?raw:undefined} onChange={next=>onChange(values.map((value,i)=>i===index?encode(next):value))}/>
  {rule.operator==='accepted'&&values.length>1&&<button type="button" className="button button--secondary" onClick={()=>onChange(values.filter((_,i)=>i!==index))}>Remove value {index+1}</button>}
 </div>)}{rule.operator==='accepted'&&values.length<30&&<button type="button" className="button button--secondary" onClick={()=>onChange([...values,''])}>Add acceptable value</button>}</div>;
}
