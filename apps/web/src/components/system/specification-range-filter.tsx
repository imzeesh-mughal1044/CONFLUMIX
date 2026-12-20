"use client";
import {useEffect,useId,useMemo,useState} from "react";
import {usePathname,useRouter,useSearchParams} from "next/navigation";
import {ThemeSelect} from "./theme-select";
import {SearchableChoice} from "./searchable-choice";
import {measurementUnits} from "@/services/measurement-units";
import "./specification-range-filter.css";

export type NumericSpecificationFacet={id:string;label:string;numericType?:string|null;units?:string[]|null};
export type SpecificationQuery={specificationId?:string;specificationMin?:string;specificationMax?:string;specificationUnit?:string};
export function specificationQuery(params:URLSearchParams):SpecificationQuery{
 const result:SpecificationQuery={};for(const key of ['specificationId','specificationMin','specificationMax','specificationUnit'] as const){const value=params.get(key);if(value!==null)result[key]=value}return result;
}
export function SpecificationRangeFilter({facets}:{facets:NumericSpecificationFacet[]}){
 const params=useSearchParams(),router=useRouter(),pathname=usePathname(),id=useId(),key=params.toString();
 const fields=useMemo(()=>[...new Map(facets.filter(field=>['integer','decimal','number','measurement'].includes(field.numericType??'')&&(field.numericType!=='measurement'||Boolean(field.units?.length))).map(field=>[field.id,field])).values()],[facets]);
 const [fieldId,setFieldId]=useState(params.get('specificationId')??''),[minimum,setMinimum]=useState(params.get('specificationMin')??''),[maximum,setMaximum]=useState(params.get('specificationMax')??''),[unit,setUnit]=useState(params.get('specificationUnit')??''),[error,setError]=useState('');
 useEffect(()=>{queueMicrotask(()=>{const current=new URLSearchParams(key);setFieldId(current.get('specificationId')??'');setMinimum(current.get('specificationMin')??'');setMaximum(current.get('specificationMax')??'');setUnit(current.get('specificationUnit')??'');setError('')})},[key]);
 const field=fields.find(value=>value.id===fieldId);
 const names=fields.map(value=>({id:value.id,label:fields.filter(other=>other.label===value.label).length>1?`${value.label} (${value.id.slice(0,8)})`:value.label}));
 function navigate(clear=false){
  if(!clear){const valid=(value:string)=>value===''||/^[+-]?(?:\d+(?:\.\d*)?|\.\d+)$/.test(value);if(!field||!valid(minimum)||!valid(maximum)||(!minimum&&!maximum)||field.numericType==='measurement'&&!field.units?.includes(unit)){setError('Choose an available numeric specification, enter a minimum or maximum, and select its unit where required.');return;}}
  const next=new URLSearchParams(key);for(const name of ['specificationId','specificationMin','specificationMax','specificationUnit','page'])next.delete(name);
  if(!clear){next.set('specificationId',fieldId);if(minimum)next.set('specificationMin',minimum);if(maximum)next.set('specificationMax',maximum);if(field?.numericType==='measurement')next.set('specificationUnit',unit);}
  setError('');router.push(`${pathname}${next.size?`?${next}`:''}`);
 }
 if(!fields.length&&!params.has('specificationId'))return null;
 return <fieldset className="shared-spec-range"><legend>Numeric specification</legend><SearchableChoice id={`${id}-field`} label="Specification" value={names.find(value=>value.id===fieldId)?.label??''} options={names.map(value=>value.label)} onChange={label=>{const value=names.find(value=>value.label===label)?.id??'';setFieldId(value);setMinimum('');setMaximum('');setUnit(fields.find(field=>field.id===value)?.units?.[0]??'');setError('')}}/>
 {field&&<><div className="shared-spec-range__bounds"><label>Minimum<input inputMode="decimal" value={minimum} maxLength={64} onChange={event=>setMinimum(event.target.value)}/></label><label>Maximum<input inputMode="decimal" value={maximum} maxLength={64} onChange={event=>setMaximum(event.target.value)}/></label></div>{field.numericType==='measurement'&&<label>Unit<ThemeSelect value={unit} onChange={event=>setUnit(event.target.value)}><option value="">Select unit</option>{field.units?.map(value=><option key={value} value={value}>{value} · {measurementUnits.find(option=>option.symbol===value)?.dimension??'measurement'}</option>)}</ThemeSelect></label>}</>}
 <small>Compatible units are compared numerically. Missing or ambiguous values are excluded.</small>{error&&<p role="alert">{error}</p>}<div className="shared-spec-range__actions"><button className="button button--secondary" type="button" onClick={()=>navigate()}>Apply specification</button>{params.has('specificationId')&&<button className="button button--secondary" type="button" onClick={()=>navigate(true)}>Clear specification</button>}</div></fieldset>;
}
