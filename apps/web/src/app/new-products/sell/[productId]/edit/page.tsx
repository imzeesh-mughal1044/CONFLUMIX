import type { Metadata } from "next";
import { ProductListingForm } from "@/components/products/product-listing-form";

type PageProps = { params: Promise<{ productId: string }> };
export async function generateMetadata(): Promise<Metadata> { return { title: "Edit TROVE Listing" }; }
export default async function EditProductListingPage({ params }: PageProps) { const { productId } = await params; return <ProductListingForm mode="edit" identifier={productId}/>; }
