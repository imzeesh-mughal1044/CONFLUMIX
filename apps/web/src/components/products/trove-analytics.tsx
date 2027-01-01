"use client";
import Image from "next/image";
import {SemanticBarChart} from "@/components/system/semantic-bar-chart";
import type {
  BrowseAnalytics,
  ProductAnalytics,
} from "@/types/trove-analytics";
const number = new Intl.NumberFormat("en-PK", { maximumFractionDigits: 1 });
const money = new Intl.NumberFormat("en-PK", {
  style: "currency",
  currency: "PKR",
  maximumFractionDigits: 0,
});
export function BrowseAnalyticsSummary({
  data,
  loading,
}: {
  data: BrowseAnalytics | null;
  loading: boolean;
}) {
  if (loading)
    return (
      <section className="trove-analysis is-loading" aria-busy="true">
        <p>Calculating catalogue statistics…</p>
      </section>
    );
  if (!data || data.status === "unavailable")
    return (
      <section className="trove-analysis is-muted">
        <strong>Catalogue insights unavailable</strong>
        <p>Product discovery remains available while analytics is offline.</p>
      </section>
    );
  if (data.status === "no_data") return <section className="trove-analysis is-muted" role="status"><strong>No catalogue activity for these filters</strong><p>The filtered set contains zero public products.</p><div className="trove-empty-chart" role="img" aria-label="Price histogram: no eligible products; no bars"><span>Products</span><strong>No observations</strong><span>Price (PKR)</span></div></section>;
  if (!data.statistics)
    return (
      <section className="trove-analysis is-muted">
        <strong>Not enough analytical data</strong>
        <p>No valid prices are available for these filters.</p>
      </section>
    );
  const stats = data.statistics;
  return (
    <section className="trove-analysis" aria-label="Catalogue statistics">
      <header>
        <div>
          <p className="section-kicker">Filtered catalogue insights</p>
          <h2>Price and availability snapshot</h2>
        </div>
        <small>
          {data.validObservations} valid of {data.totalObservations} records
        </small>
      </header>
      <div className="trove-analysis__metrics">
        <Metric label="Mean price" value={money.format(stats.meanPrice)} />
        <Metric label="Median price" value={money.format(stats.medianPrice)} />
        <Metric label="Price range" value={money.format(stats.priceRange)} />
        <Metric
          label="Available"
          value={
            stats.availabilityPercentage === null
              ? "Unavailable"
              : `${number.format(stats.availabilityPercentage)}%`
          }
        />
        <Metric
          label="Leading category"
          value={stats.mostFrequentCategory ?? "Unavailable"}
        />
      </div>
      {(data.charts || data.histogramBins || data.categoryAvailabilityRows) && (
        <div className="trove-analysis__charts">
          {(data.histogramBins || data.charts?.priceHistogram) && (
            <figure>
              {data.histogramBins ? <SemanticBarChart title="Product price distribution" rows={data.histogramBins.map(bin => ({label: `${money.format(bin.from)}–${money.format(bin.to)}`, value: bin.count}))} x="Price (PKR)" y="Products"/> : <LegacyChartImage><Image
                unoptimized
                src={data.charts!.priceHistogram!}
                width={832}
                height={416}
                alt="Histogram of valid product prices for the current filters"
              /></LegacyChartImage>}
              <figcaption>Complete filtered price distribution.</figcaption>
            </figure>
          )}
          {(data.categoryAvailabilityRows || data.charts?.categoryAvailability) && (
            <figure>
              {data.categoryAvailabilityRows ? <SemanticBarChart title="Availability by category" rows={data.categoryAvailabilityRows} x="Category" y="Available (%)" height={442} series={2}/> : <LegacyChartImage><Image
                unoptimized
                src={data.charts!.categoryAvailability!}
                width={832}
                height={442}
                alt="Bar chart of product availability percentages by category"
              /></LegacyChartImage>}
              <figcaption>Availability percentage by category.</figcaption>
            </figure>
          )}
        </div>
      )}
    </section>
  );
}
export function ProductCompleteness({
  data,
}: {
  data: ProductAnalytics | null;
}) {
  const value = data?.listingCompletenessPercentage;
  return (
    <article>
      <span>
        {value === null || value === undefined
          ? "Unavailable"
          : `${number.format(value)}% complete`}
      </span>
      <h3>Listing completeness</h3>
      <p>
        Applicable information currently recorded. This is not a seller trust
        score.
      </p>
    </article>
  );
}
export function ProductRatingAnalysis({
  data,
}: {
  data: ProductAnalytics | null;
}) {
  if (!data) return <p className="missing-state">Rating analysis is temporarily unavailable.</p>;
  if (!data.validObservations)
    return (
      <div className="missing-state"><p>No published buyer ratings are available for analysis.</p><div className="trove-empty-chart" role="img" aria-label="Rating distribution: no published reviews for ratings one through five"><span>Reviews</span><strong>No observations</strong><span>Rating · 1 2 3 4 5</span></div></div>
    );
  return (
    <div className="product-review-analysis">
      <p>
        <strong>{number.format(data.meanRating ?? 0)}</strong> mean ·{" "}
        <strong>{number.format(data.medianRating ?? 0)}</strong> median ·{" "}
        {data.validObservations} valid reviews
      </p>
      <SemanticBarChart title="Rating frequency for values one through five" rows={[1,2,3,4,5].map(rating => ({label: String(rating), value: data.ratingFrequency[String(rating)]}))} x="Rating" y="Reviews" width={754} height={403}/>
      {data.mostFrequentReturnReason && (
        <p>
          Most frequent supported return reason:{" "}
          <strong>{data.mostFrequentReturnReason.replaceAll("_", " ")}</strong>.
        </p>
      )}
    </div>
  );
}

function LegacyChartImage({children}: {children: React.ReactNode}) {
  return <div className="legacy-analytics-image"><div className="legacy-analytics-image__light">{children}</div><p className="legacy-analytics-image__dark" role="status">Theme-aware chart data requires the updated analytics service. Recorded statistics remain available above.</p></div>;
}
function Metric({ label, value }: { label: string; value: string }) {
  return (
    <article>
      <span>{label}</span>
      <strong>{value}</strong>
    </article>
  );
}
