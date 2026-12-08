"use client";

import Image from "next/image";
import Link from "next/link";
import {useCallback,useEffect,useState} from "react";
import {useSearchParams} from "next/navigation";
import {getAuthClient} from "@/lib/auth";
import {getOwnStore} from "@/lib/seller-api";
import {listOwnedProducts,type ApiProduct,type ProductListFilters} from "@/services/product-api";

type Row={product:ApiProduct;image:string};
export function SellerProductsLive(){
  const searchParams=useSearchParams();
  const publishedId=searchParams.get("published");
  const [rows,setRows]=useState<Row[]>([]),[error,setError]=useState(""),[loading,setLoading]=useState(true),[storeId,setStoreId]=useState("");
  const [filters,setFilters]=useState<ProductListFilters>({status:"",availability:"",sort:""});
  const refresh=useCallback(async()=>{setLoading(true);setError("");try{
    const [products,store]=await Promise.all([listOwnedProducts(filters),getOwnStore()]);setStoreId(store.id);
    const client=getAuthClient();const mapped=await Promise.all(products.map(async(product)=>{const media=product.media.find(item=>item.isPrimary)??product.media[0];const signed=media?await client.storage.from("product-media").createSignedUrl(media.objectPath,3600):null;return{product,image:signed?.data?.signedUrl??"/products/home.jpg"};}));setRows(mapped);
  }catch(e){setError(e instanceof Error?e.message:"Products could not be loaded.");}finally{setLoading(false);}},[filters]);
  useEffect(()=>{const timer=window.setTimeout(()=>void refresh(),0);return()=>window.clearTimeout(timer);},[refresh]);
  return <main className="manage-products page-container"><header className="management-header"><div><Link className="management-back" href="/dashboard/new-products">← Seller dashboard</Link><p className="section-kicker">TROVE Seller Center</p><h1>Manage Products</h1><p>Drafts and published products saved to your store.</p></div><div className="management-header__actions"><button className="button button--secondary" type="button" onClick={()=>void refresh()} disabled={loading}>Refresh listings</button>{storeId&&<Link className="button button--secondary" href={`/stores/${storeId}`}>View storefront</Link>}<Link className="button button--primary" href="/new-products/sell/new">Add product</Link></div></header>
    {publishedId&&<p className="seller-success" role="status">Listing published and added to your Seller Center catalogue.</p>}
    <form className="management-filters" onSubmit={(event)=>{event.preventDefault();void refresh();}}><label>Search<input value={filters.search??""} onChange={(event)=>setFilters({...filters,search:event.target.value})} placeholder="Title or SKU"/></label><label>Status<select value={filters.status??""} onChange={(event)=>setFilters({...filters,status:event.target.value as ProductListFilters["status"]})}><option value="">All statuses</option><option value="draft">Draft</option><option value="published">Published</option></select></label><label>Availability<select value={filters.availability??""} onChange={(event)=>setFilters({...filters,availability:event.target.value as ProductListFilters["availability"]})}><option value="">All stock</option><option value="in_stock">In stock</option><option value="low_stock">Low stock</option><option value="out_of_stock">Out of stock</option></select></label><label>Sort<select value={filters.sort??""} onChange={(event)=>setFilters({...filters,sort:event.target.value})}><option value="">Recently updated</option><option value="name">Name</option><option value="price_asc">Price low to high</option><option value="price_desc">Price high to low</option><option value="quantity_asc">Quantity low to high</option><option value="quantity_desc">Quantity high to low</option></select></label><button className="button button--secondary" type="submit" disabled={loading}>Apply filters</button></form>
    {loading?<p role="status">Loading your products…</p>:error?<p role="alert">{error}</p>:rows.length===0?<div className="management-empty"><h2>No products yet</h2><p>Save a draft to begin.</p></div>:<div className="management-table-wrap"><table className="management-table"><thead><tr><th>Product</th><th>SKU</th><th>Price</th><th>Stock</th><th>Status</th><th>Actions</th></tr></thead><tbody>{rows.map(({product,image})=><tr key={product.id}><td><div className="table-product"><Image src={image} alt="" width={56} height={56} unoptimized/><strong>{product.title}</strong></div></td><td>{product.sku??"—"}</td><td>Rs {Number(product.price).toLocaleString("en-PK")}</td><td>{product.quantity}</td><td>{product.status}</td><td><Link href={`/new-products/sell/${product.id}/edit`}>Edit</Link> · <Link href={`/new-products/sell/${product.id}/quality`}>Quality</Link>{product.status==="published"&&<> · <Link href={`/new-products/${product.id}`}>View</Link></>}</td></tr>)}</tbody></table></div>}
  </main>;
}
