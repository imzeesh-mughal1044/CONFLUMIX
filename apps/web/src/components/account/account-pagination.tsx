"use client";

export function AccountPagination({page,total,pageSize,onPageChange,loading=false,label="History pages"}:{page:number;total:number;pageSize:number;onPageChange:(page:number)=>void;loading?:boolean;label?:string}){
 const pages=Math.max(1,Math.ceil(total/pageSize));
 return <nav className="account-pagination" aria-label={label}><button className="button button--secondary" type="button" disabled={loading||page<=1} onClick={()=>onPageChange(page-1)}>Previous</button><div aria-live="polite"><span>{total} {total===1?'record':'records'}</span><span>Page {page} of {pages}</span></div><button className="button button--secondary" type="button" disabled={loading||page>=pages} onClick={()=>onPageChange(page+1)}>Next</button></nav>;
}
