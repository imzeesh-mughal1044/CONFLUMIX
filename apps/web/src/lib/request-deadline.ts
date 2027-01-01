/** Bound session lookup and network work even when a dependency ignores cancellation. */
export async function withRequestDeadline<T>(operation:(signal:AbortSignal)=>Promise<T>,signal?:AbortSignal,timeoutMs=25000,timeoutMessage="HAVEN information took too long to load. Please retry."):Promise<T>{
 const controller=new AbortController();
 let timer:ReturnType<typeof setTimeout>|undefined,onAbort=()=>{};
 const interrupted=new Promise<never>((_resolve,reject)=>{
  onAbort=()=>{reject(new DOMException("Request cancelled","AbortError"));controller.abort()};
  if(signal?.aborted){onAbort();return}
  signal?.addEventListener("abort",onAbort,{once:true});
  if(timeoutMs>0)timer=setTimeout(()=>{reject(new Error(timeoutMessage));controller.abort()},timeoutMs);
 });
 try{return await Promise.race([interrupted,Promise.resolve().then(()=>{
  if(controller.signal.aborted)throw new DOMException("Request cancelled","AbortError");
  return operation(controller.signal);
 })])}finally{clearTimeout(timer);signal?.removeEventListener("abort",onAbort)}
}
