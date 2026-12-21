import React,{useState} from 'react';
import {createRoot} from 'react-dom/client';
import {DynamicAttributeFields,type TypedValue,type AttributeSpec} from '@/components/system/dynamic-attribute-fields';
import {FeedbackProvider,confirmAction} from '@/components/system/feedback-provider';
import {ListingSpecificationsEditor,type ListingSpecification} from '@/components/products/listing-specifications-editor';

const definitions:AttributeSpec[]=[
 {id:'brand',label:'Manufacturer or actual descriptive brand',type:'single',options:['Existing manufacturer','Regional maker'],allowCustom:true},
 {id:'mass',label:'Maximum supported equipment weight',type:'measurement',units:['g','kg'],minimum:0},
 {id:'dimensions',label:'Printed learning material dimensions with a deliberately long descriptive name',type:'dimensions',components:['width','height'],units:['cm','in']},
 {id:'condition',label:'Working and safe to operate',type:'boolean'},
 {id:'options',label:'Supported connectivity and included equipment',type:'multi',options:['Wi-Fi','Bluetooth','USB-C'],allowCustom:true},
 {id:'quantity',label:'Number of complete items',type:'integer',minimum:0},
 {id:'expiry',label:'Actual expiry date',type:'date'},
 {id:'url',label:'Original supporting reference URL',type:'url'},
];
function App(){
 const [listingSpecs,setListingSpecs]=useState<ListingSpecification[]>([{id:'controlled-specification',label:'Actual additional supported load for this individual listing',dataType:'measurement',unit:'kg',value:{value:'7.25',unit:'kg'}}]);
 const [values,setValues]=useState<Record<string,TypedValue>>({mass:{value:'12.5',unit:'kg'},dimensions:{width:'21',height:'29.7',unit:'cm'},condition:false,quantity:'20',options:['Wi-Fi'],expiry:'2027-01-30',url:'https://example.org/reference'}),[result,setResult]=useState('No confirmation yet');
 return <FeedbackProvider><main style={{maxWidth:1120,margin:'24px auto',padding:20}}><h1>Controlled shared component verification</h1><p>This page uses actual shared components and stylesheet sources. It is not authenticated marketplace acceptance.</p><DynamicAttributeFields definitions={definitions} values={values} onChange={(key,value)=>setValues(old=>({...old,[key]:value}))}/><ListingSpecificationsEditor values={listingSpecs} onChange={setListingSpecs}/><button className="button button--secondary" id="confirm-fixture" onClick={async()=>setResult(await confirmAction('Remove the disposable controlled test selection?')?'Confirmed':'Cancelled')}>Test confirmation</button><p role="status">{result}</p><output id="values" style={{display:'block',overflowWrap:'anywhere',marginTop:20}}>{JSON.stringify(values)}</output></main></FeedbackProvider>;
}
createRoot(document.getElementById('root')!).render(<App/>);
