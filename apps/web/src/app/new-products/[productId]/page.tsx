import type { Metadata } from "next";
import { PublicProductPage } from "@/components/products/public-product-page";

type PageProps = { params: Promise<{ productId: string }> };

export async function generateMetadata(): Promise<Metadata> {
  return { title: `TROVE product | CONFLUMIX`, description: "Product details from the TROVE marketplace." };
}

export default async function ProductPage({ params }: PageProps) {
  const { productId } = await params;
  return <PublicProductPage identifier={productId}/>;
}
