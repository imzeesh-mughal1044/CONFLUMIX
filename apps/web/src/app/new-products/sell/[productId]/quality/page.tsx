import type { Metadata } from "next";
import { ProductQualityCheck } from "@/components/products/product-quality-check";

type PageProps = { params: Promise<{ productId: string }> };

export async function generateMetadata(): Promise<Metadata> {
  return { title: "TROVE Listing Quality Check" };
}

export default async function ProductQualityPage({ params }: PageProps) {
  const { productId } = await params;
  return <ProductQualityCheck identifier={productId} />;
}
