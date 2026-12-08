"use client";
import { useEffect,useState } from "react";
import { findPublicProduct } from "@/services/products";
import {getPublicTroveProduct,toProduct} from "@/services/public-product-api";
import type { Product } from "@/types/products";
import { ProductDetailsPage,ProductNotFound } from "./product-details-page";
export function PublicProductPage({identifier,initial}:{identifier:string;initial?:Product}){const [product,setProduct]=useState<Product|undefined>(initial),[ready,setReady]=useState(Boolean(initial));useEffect(()=>{let active=true;void(async()=>{let found:Product|undefined;if(/^[0-9a-f-]{36}$/i.test(identifier)){try{found=toProduct(await getPublicTroveProduct(identifier));}catch{found=undefined;}}else found=findPublicProduct(identifier);if(active){setProduct(found);setReady(true);}})();return()=>{active=false;};},[identifier]);if(!ready)return <div className="route-loading">Loading product…</div>;return product?<ProductDetailsPage product={product}/>:<ProductNotFound/>}
