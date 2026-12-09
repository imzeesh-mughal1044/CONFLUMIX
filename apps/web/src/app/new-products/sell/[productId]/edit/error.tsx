"use client";

import Link from "next/link";

export default function EditListingError({ reset }: { error: Error & { digest?: string }; reset: () => void }) {
  return (
    <main className="product-not-found" role="alert">
      <p className="section-kicker">Edit listing</p>
      <h1>The listing editor could not be loaded</h1>
      <p>We could not load this saved listing. Your existing product data was not changed.</p>
      <div className="seller-required-actions">
        <button className="button button--primary" type="button" onClick={() => reset()}>Try again</button>
        <Link className="button button--secondary" href="/dashboard/new-products/products">Return to Manage Products</Link>
      </div>
    </main>
  );
}
