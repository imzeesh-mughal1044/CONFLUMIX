/** datetime-local is presented in the browser timezone; persisted values always include UTC. */
export function localAttributeDateTime(iso:string){
 const date=new Date(iso);
 if(!Number.isFinite(date.getTime()))return "";
 const pad=(n:number)=>String(n).padStart(2,"0");
 return `${date.getFullYear()}-${pad(date.getMonth()+1)}-${pad(date.getDate())}T${pad(date.getHours())}:${pad(date.getMinutes())}`;
}
export function utcAttributeDateTime(local:string){
 if(!local)return "";
 const date=new Date(local);
 return Number.isFinite(date.getTime())?date.toISOString():"";
}
