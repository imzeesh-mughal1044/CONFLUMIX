"use client";
import {heatmapBackground} from "@/lib/chart-theme";
import {ThemeSelect} from "@/components/system/theme-select";

import Image from "next/image";
import Link from "next/link";
import { useCallback, useEffect, useState } from "react";
import { PublicShell } from "@/components/public/public-shell";
import {
  getReusePriceBenchmark,
  type ReuseBenchmarkResult,
} from "@/services/reuse-benchmark";
import { getPublicReuseDetail } from "@/services/public-reuse-api";
import { getOwnedReuseListing } from "@/services/reuse-listing-api";
import type { ReuseListing } from "@/types/reuse";

type ViewState =
  | { kind: "loading" }
  | { kind: "missing" }
  | { kind: "failure"; listing: ReuseListing; draft: boolean }
  | { kind: "ready"; listing: ReuseListing; draft: boolean; result: ReuseBenchmarkResult };

const money = new Intl.NumberFormat("en-PK", {
  style: "currency",
  currency: "PKR",
  maximumFractionDigits: 0,
});

export function ReusePriceBenchmarkPage({ itemId }: { itemId: string }) {
  const [state, setState] = useState<ViewState>({ kind: "loading" });
  const [source, setSource] = useState<"asking" | "completed">("asking");
  const [scope, setScope] = useState<"exact" | "model" | "brand">("model");
  const [condition, setCondition] = useState<"same" | "all">("same");
  const [location, setLocation] = useState<"same" | "all">("all");
  const [days, setDays] = useState<90 | 365 | 0>(365);
  const readListing = useCallback(async () => {
    const publicListing = await getPublicReuseDetail(itemId);
    if (publicListing) return { listing: publicListing, draft: false };
    try {
      const draft = await getOwnedReuseListing(itemId, "", "", "professional").catch(() =>
        getOwnedReuseListing(itemId, "", "", "personal"));
      return draft.lifecycle === "draft" ? { listing: draft, draft: true } : null;
    } catch { return null; }
  }, [itemId]);
  const load = useCallback(async () => {
    const selected = await readListing();
    if (!selected) {
      setState({ kind: "missing" });
      return;
    }
    const { listing, draft } = selected;
    try {
      const result = await getReusePriceBenchmark(listing, source, scope, condition, location, days, draft);
      setState({ kind: "ready", listing, draft, result });
    } catch {
      setState({ kind: "failure", listing, draft });
    }
  }, [readListing, source, scope, condition, location, days]);

  useEffect(() => {
    let active = true;
    void readListing().then(async (selected) => {
      if (!active) return;
      if (!selected) {
        setState({ kind: "missing" });
        return;
      }
      const { listing, draft } = selected;
      try {
        const result = await getReusePriceBenchmark(listing, source, scope, condition, location, days, draft);
        if (active) setState({ kind: "ready", listing, draft, result });
      } catch {
        if (active) setState({ kind: "failure", listing, draft });
      }
    }).catch(() => { if (active) setState({ kind: "missing" }); });
    return () => {
      active = false;
    };
  }, [readListing, source, scope, condition, location, days]);

  if (state.kind === "loading") {
    return (
      <PublicShell>
        <div className="route-loading" role="status">
          Loading listing and benchmark evidence…
        </div>
      </PublicShell>
    );
  }

  if (state.kind === "missing") {
    return (
      <PublicShell>
        <main className="reuse-benchmark-page">
          <div className="page-container reuse-benchmark-boundary">
            <p className="section-kicker">Fair market price benchmark</p>
            <h1>Listing not found</h1>
            <p>The requested Reuse listing is unavailable or not published.</p>
            <Link className="button button--primary" href="/reuse/browse">
              Browse Reuse listings
            </Link>
          </div>
        </main>
      </PublicShell>
    );
  }

  const { listing } = state;
  const backHref = state.draft ? listing.sellerPathway === "personal" ? `/account/reuse/listings/${listing.id}/edit` : `/reuse/sell/${listing.id}/edit` : `/reuse/${listing.id}`;
  const image = state.draft ? undefined : listing.media[0];
  return (
    <PublicShell>
      <main className="reuse-benchmark-page">
        <div className="page-container">
          <nav className="reuse-detail-breadcrumb" aria-label="Breadcrumb">
            <Link href="/reuse">Reuse</Link>
            <span>/</span>
            <Link href={backHref}>{listing.title}</Link>
            <span>/</span>
            <span aria-current="page">Price benchmark</span>
          </nav>

          <header className="reuse-benchmark-header">
            <p className="section-kicker">{source === "asking" ? "Current asking-price evidence" : "Completed merchandise-sale evidence"}</p>
            <h1>Fair Market Price Benchmark</h1>
            <p>
              Compare the seller&apos;s asking price with genuinely comparable {source === "asking" ? "active listings" : "completed, settled sales"}. Asking prices and completed sales remain separate.
            </p>
          </header>

          <div className="reuse-benchmark-controls">
            <label>Price evidence <ThemeSelect value={source} onChange={event => setSource(event.target.value as "asking" | "completed")}>
              <option value="asking">Current asking prices</option>
              <option value="completed">Completed merchandise sales</option>
            </ThemeSelect></label>
            <label>Comparable group <ThemeSelect value={scope} onChange={event => setScope(event.target.value as "exact" | "model" | "brand")}>
              <option value="exact">Exact recorded specs</option>
              <option value="model">Same model</option>
              <option value="brand">Same brand</option>
            </ThemeSelect></label>
            <label>Product condition <ThemeSelect value={condition} onChange={event => setCondition(event.target.value as "same" | "all")}>
              <option value="same">Same condition</option><option value="all">All conditions, shown together</option>
            </ThemeSelect></label>
            <label>Location <ThemeSelect value={location} onChange={event => setLocation(event.target.value as "same" | "all")}>
              <option value="all">All locations</option><option value="same">Same locality</option>
            </ThemeSelect></label>
            <label>Observation period <ThemeSelect value={days} onChange={event => setDays(Number(event.target.value) as 90 | 365 | 0)}>
              <option value={90}>Last 90 days</option><option value={365}>Last 365 days</option><option value={0}>All recorded dates</option>
            </ThemeSelect></label>
          </div>
          <p className="reuse-benchmark-cohort">Active cohort: {scope === "exact" ? "exact recorded specifications" : scope === "model" ? "same model" : "same brand and category"}; {condition === "same" ? `same ${listing.condition} condition` : "all conditions"}; {location === "same" ? `same ${listing.locality || "unspecified"} locality` : "all localities"}; {days === 0 ? "all recorded dates" : `last ${days} days`}; {source === "asking" ? "public asking prices" : "completed, settled merchandise prices"}.</p>

          <section className="reuse-benchmark-listing" aria-labelledby="benchmark-listing-title">
            <div className="reuse-benchmark-listing__image">
              {image ? (
                <Image
                  src={image.src}
                  alt={image.alt}
                  fill
                  sizes="(max-width: 600px) 96px, 180px"
                  unoptimized
                />
              ) : (
                <span>Image unavailable</span>
              )}
            </div>
            <div>
              <p className="section-kicker">{listing.category}</p>
              <h2 id="benchmark-listing-title">{listing.title}</h2>
              <dl>
                <div><dt>Seller&apos;s asking price</dt><dd>{money.format(listing.askingPrice)}</dd></div>
                <div><dt>Condition</dt><dd>{listing.condition}</dd></div>
                {listing.brand && <div><dt>Brand</dt><dd>{listing.brand}</dd></div>}
                {listing.model && <div><dt>Model</dt><dd>{listing.model}</dd></div>}
              </dl>
              <p className="reuse-benchmark-asking-note">
                {state.draft ? "This is your private draft asking price. It is excluded from public comparable evidence until published." : "This is the seller's current requested amount, not a completed sale price or benchmark result."}
              </p>
            </div>
          </section>

          {state.kind === "failure" ? (
            <BenchmarkFailure
              onRetry={() => {
                setState({ kind: "loading" });
                void load();
              }}
            />
          ) : state.result.status === "insufficient" ? (
            <InsufficientBenchmark result={state.result} source={source} />
          ) : (
            <AvailableBenchmark listing={listing} result={state.result} source={source} />
          )}

          {state.kind === "ready" && state.result.comparableListings.length > 0 &&
            <section className="reuse-benchmark-method" aria-labelledby="comparable-listings-title">
              <h2 id="comparable-listings-title">Public comparable listings</h2>
              <p>These active listings match the selected category, brand, model or attributes, condition, location and date filters. Their prices are seller requests.</p>
              <div className="reuse-benchmark-comparables">
                {state.result.comparableListings.map(entry => <Link key={entry.id} href={`/reuse/${entry.id}`}>
                  {entry.imageUrl && <Image src={`${process.env.NEXT_PUBLIC_API_BASE_URL}${entry.imageUrl}`} alt="" width={80} height={80} unoptimized />}
                  <span><strong>{entry.title}</strong><small>{entry.sellerPathway === "personal" ? "Community asking price" : "Professional asking price"} · {entry.condition} · {entry.locality || "Location not supplied"}</small></span>
                  <b>{money.format(entry.askingPrice)}</b>
                </Link>)}
              </div>
            </section>}

          <section className="reuse-benchmark-method">
            <h2>Recorded asking-price history</h2>
            <p>This timeline covers this listing&apos;s persisted asking-price changes only. It does not reconstruct historical market prices.</p>
            {listing.priceHistory.length > 1 ? <AskingPriceHistory entries={listing.priceHistory} /> :
              <p role="status">No price change has been recorded for this listing.</p>}
          </section>

          <section className="reuse-benchmark-method" aria-labelledby="benchmark-method-title">
            <h2 id="benchmark-method-title">Methodology and limitations</h2>
            <div>
              <article><strong>Evidence source</strong><p>{source === "asking" ? "This view uses current asking prices from active listings." : "This view uses completed, settled merchandise prices only; delivery and total order amounts are excluded."} Asking prices, offers, accepted offers and completed sales remain distinct.</p></article>
              <article><strong>Comparable selection</strong><p>The group selector chooses the same model and recorded specifications, same model with specification differences, or the same brand and category. Condition, locality and date are explicit filters. This listing is excluded; groups never broaden automatically.</p></article>
              <article><strong>Statistical method</strong><p>The middle 50% is the 25th–75th percentile range. At least five valid prices must remain after 1.5-IQR outlier screening.</p></article>
              <article><strong>Interpretation</strong><p>A benchmark is an estimate, not a formal appraisal, guaranteed sale price, binding offer, or automatic pricing recommendation.</p></article>
            </div>
          </section>

          <div className="reuse-benchmark-actions">
            <Link className="button button--primary" href={backHref}>
              {state.draft ? "Back to draft" : "Back to listing"}
            </Link>
            <Link className="button button--secondary" href="/reuse/browse">
              Browse similar listings
            </Link>
          </div>
        </div>
      </main>
    </PublicShell>
  );
}

function InsufficientBenchmark({
  result,
  source,
}: {
  result: Extract<ReuseBenchmarkResult, { status: "insufficient" }>;
  source: "asking" | "completed";
}) {
  return (
    <section className="reuse-benchmark-result is-insufficient" role="status" aria-labelledby="benchmark-result-title">
      <p className="section-kicker">Benchmark result</p>
      <h2 id="benchmark-result-title">Reliable benchmark unavailable</h2>
      <p>{result.reason}</p>
      <dl>
        <div><dt>Valid comparable {source === "asking" ? "asking prices" : "completed merchandise prices"}</dt><dd>{result.comparableCount ?? "Not available"}</dd></div>
        <div><dt>Minimum evidence threshold</dt><dd>{result.minimumCount}</dd></div>
        <div><dt>Benchmark chart</dt><dd>Not shown without valid values</dd></div>
      </dl>
    </section>
  );
}

function BenchmarkFailure({ onRetry }: { onRetry: () => void }) {
  return (
    <section className="reuse-benchmark-result is-failure" role="alert">
      <p className="section-kicker">Analytics service</p>
      <h2>Benchmark temporarily unavailable</h2>
      <p>The listing remains available, but its benchmark result could not be loaded.</p>
      <button className="button button--secondary" type="button" onClick={onRetry}>Try again</button>
    </section>
  );
}

function AvailableBenchmark({
  listing,
  result,
  source,
}: {
  listing: ReuseListing;
  result: Extract<ReuseBenchmarkResult, { status: "available" }>;
  source: "asking" | "completed";
}) {
  const min = Math.min(result.lowerBound, listing.askingPrice);
  const max = Math.max(result.upperBound, listing.askingPrice);
  const span = Math.max(max - min, 1);
  const lower = ((result.lowerBound - min) / span) * 100;
  const upper = ((result.upperBound - min) / span) * 100;
  const asking = ((listing.askingPrice - min) / span) * 100;
  return (
    <section className="reuse-benchmark-result is-available" aria-labelledby="benchmark-result-title">
      <p className="section-kicker">Benchmark result</p>
      <h2 id="benchmark-result-title">{money.format(result.lowerBound)}–{money.format(result.upperBound)}</h2>
      <p>25th–75th percentile range from {result.comparableCount} valid comparable {source === "asking" ? "active asking prices" : "completed merchandise sale prices"}.</p>
      <p>This listing&apos;s asking price is <strong>{result.statistics.position === "below" ? "below" : result.statistics.position === "above" ? "above" : "within"} the typical observed range</strong>. Condition, accessories, warranty and age can affect prices; this is not a quality judgment.</p>
      <div className="reuse-benchmark-chart" role="img" aria-label={`Benchmark range ${money.format(result.lowerBound)} to ${money.format(result.upperBound)}. Seller asking price ${money.format(listing.askingPrice)}.`}>
        <span className="reuse-benchmark-chart__range" style={{ left: `${lower}%`, width: `${Math.max(upper - lower, 2)}%` }} />
        <span className="reuse-benchmark-chart__asking" style={{ left: `${asking}%` }} />
      </div>
      <div className="reuse-benchmark-legend"><span><i />Benchmark range</span><span><i />Seller asking price</span></div>
      <BenchmarkBoxPlot result={result} />
      <dl>
        <div><dt>Valid comparables</dt><dd>{result.comparableCount}</dd></div>
        <div><dt>Evidence quality</dt><dd>{result.statistics.adequacy === "adequate" ? "Adequate sample" : "Limited sample"}</dd></div>
        <div><dt>Median</dt><dd>{money.format(result.statistics.median)}</dd></div>
        <div><dt>Mean</dt><dd>{money.format(result.statistics.mean)}</dd></div>
        <div><dt>Observed minimum</dt><dd>{money.format(result.statistics.min)}</dd></div>
        <div><dt>Observed maximum</dt><dd>{money.format(result.statistics.max)}</dd></div>
        <div><dt>Standard deviation</dt><dd>{money.format(result.statistics.standardDeviation)}</dd></div>
        <div><dt>Potential outliers excluded from range</dt><dd>{result.statistics.excludedOutliers}</dd></div>
        <div><dt>Difference from median</dt><dd>{money.format(result.statistics.askingDifferenceFromMedian)} ({result.statistics.askingPercentageDifferenceFromMedian ?? 0}%)</dd></div>
        <div><dt>Dimensions</dt><dd>{result.dimensions.join(", ")}</dd></div>
        <div><dt>Evidence coverage</dt><dd>{result.coverageStart && result.coverageEnd ? `${result.coverageStart} to ${result.coverageEnd}` : "Not provided"}</dd></div>
      </dl>
      {result.statistics.histogram.length > 0 && <div className="reuse-benchmark-distribution">
        <h3>Comparable asking price distribution</h3>
        <div className="reuse-benchmark-distribution__bars" role="img" aria-label="Histogram of comparable asking prices">
          {result.statistics.histogram.map((bin, index) => <div key={index} title={`${money.format(bin.from)} to ${money.format(bin.to)}: ${bin.count} listings`}>
            <strong>{bin.count}</strong><span style={{ height: `${Math.max(4, bin.count / Math.max(...result.statistics.histogram.map(item => item.count)) * 100)}%` }} />
            <small>{money.format(bin.from)}</small>
          </div>)}
        </div>
      </div>}
      {source === "asking" ? (result.historicalTrend.length >= 2 ?
        <MarketAskingTrend points={result.historicalTrend} /> :
        <p>Comparable market asking-price history: fewer than two months have sufficient recorded price-change observations.</p>) :
        <p>Completed-sale history is withheld until enough settled sales can support period aggregates.</p>}
      {source === "completed" && (result.pairedComparison.length > 0 ?
        <PairedSaleComparison groups={result.pairedComparison} correlation={result.pairedCorrelation} /> :
        <p>Asking versus completed-price comparison: no direct or negotiated subgroup meets the privacy floor.</p>)}
      {result.conditionGroups.length >= 2 ? <BenchmarkGroupChart title="Median by condition" groups={result.conditionGroups} /> : <p>Condition comparison: insufficient groups with valid observations.</p>}
      {result.locationGroups.length >= 2 ? <BenchmarkGroupChart title="Median by locality" groups={result.locationGroups} /> : <p>Geographic comparison: insufficient groups with valid observations.</p>}
      {result.specificationHeatmap ? <SpecificationHeatmap data={result.specificationHeatmap} /> : <p>Specification and condition heatmap: insufficient grouped attribute observations.</p>}
    </section>
  );
}

function BenchmarkBoxPlot({ result }: { result: Extract<ReuseBenchmarkResult, { status: "available" }> }) {
  const stats = result.statistics;
  const spread = Math.max(stats.max - stats.min, 1);
  const x = (value: number) => 24 + (value - stats.min) / spread * 552;
  return <div className="reuse-benchmark-boxplot">
    <h3>Price spread and quartiles</h3>
    <svg viewBox="0 0 600 92" role="img" aria-label={`Minimum ${money.format(stats.min)}, first quartile ${money.format(result.lowerBound)}, median ${money.format(stats.median)}, third quartile ${money.format(result.upperBound)}, maximum ${money.format(stats.max)}`}>
      <line x1={x(stats.min)} x2={x(stats.max)} y1="42" y2="42" stroke="var(--text-secondary)" strokeWidth="3" />
      <line x1={x(stats.min)} x2={x(stats.min)} y1="28" y2="56" stroke="var(--text-secondary)" strokeWidth="3" />
      <line x1={x(stats.max)} x2={x(stats.max)} y1="28" y2="56" stroke="var(--text-secondary)" strokeWidth="3" />
      <rect x={x(result.lowerBound)} y="22" width={Math.max(x(result.upperBound) - x(result.lowerBound), 2)} height="40" rx="7" fill="var(--text-secondary)" stroke="var(--text-secondary)" strokeWidth="2" />
      <line x1={x(stats.median)} x2={x(stats.median)} y1="22" y2="62" stroke="var(--text-secondary)" strokeWidth="4" />
      <text x="24" y="84" fontSize="12" fill="var(--text-secondary)">{money.format(stats.min)}</text>
      <text x="576" y="84" textAnchor="end" fontSize="12" fill="var(--text-secondary)">{money.format(stats.max)}</text>
    </svg>
    <p>Whiskers show observed minimum and maximum after {stats.excludedOutliers} potential outlier{stats.excludedOutliers === 1 ? "" : "s"} excluded from the displayed range. The box shows Q1 to Q3; the line marks the median.</p>
  </div>;
}

function BenchmarkGroupChart({ title, groups }: { title: string;
  groups: { label: string; count: number; median: number }[] }) {
  if (groups.length < 2) return null;
  const max = Math.max(...groups.map(group => group.median));
  return <div className="reuse-benchmark-distribution">
    <h3>{title}</h3><p>Groups with too few observations are omitted; differences may reflect specifications and age.</p>
    <div className="reuse-benchmark-distribution__bars" role="img" aria-label={`${title} comparison`}>
      {groups.map(group => <div key={group.label} title={`${group.label}: median ${money.format(group.median)} from ${group.count} observations`}>
        <strong>{money.format(group.median)}</strong>
        <span style={{ height: `${Math.max(4, group.median / max * 100)}%` }} />
        <small>{group.label} · n={group.count}</small>
      </div>)}
    </div>
  </div>;
}

function AskingPriceHistory({ entries }: { entries: ReuseListing["priceHistory"] }) {
  const ordered = [...entries].sort((a, b) => a.changedAt.localeCompare(b.changedAt));
  const prices = ordered.map(entry => entry.askingPrice);
  const min = Math.min(...prices), max = Math.max(...prices);
  const points = ordered.map((entry, index) => `${32 + index / Math.max(1, ordered.length - 1) * 536},${140 - (entry.askingPrice - min) / Math.max(1, max - min) * 110}`).join(" ");
  return <div className="reuse-benchmark-history">
    <svg viewBox="0 0 600 175" role="img" aria-label={`Recorded asking prices from ${money.format(prices[0])} to ${money.format(prices.at(-1) ?? 0)}`}>
      <line x1="32" x2="568" y1="140" y2="140" stroke="var(--text-secondary)" />
      <polyline points={points} fill="none" stroke="var(--text-secondary)" strokeWidth="3" strokeLinejoin="round" />
      {ordered.map((entry, index) => <circle key={entry.id} cx={32 + index / Math.max(1, ordered.length - 1) * 536}
        cy={140 - (entry.askingPrice - min) / Math.max(1, max - min) * 110} r="5" fill="var(--text-secondary)">
        <title>{new Date(entry.changedAt).toLocaleDateString("en-PK")}: {money.format(entry.askingPrice)}</title>
      </circle>)}
    </svg>
    <div className="reuse-benchmark-history__dates"><span>{new Date(ordered[0].changedAt).toLocaleDateString("en-PK")}</span>
      <span>{new Date(ordered.at(-1)!.changedAt).toLocaleDateString("en-PK")}</span></div>
  </div>;
}

function SpecificationHeatmap({ data }: { data: NonNullable<Extract<ReuseBenchmarkResult,
  { status: "available" }>["specificationHeatmap"]> }) {
  const specifications = [...new Set(data.cells.map(cell => cell.specification))].sort();
  const conditions = [...new Set(data.cells.map(cell => cell.condition))].sort();
  const highest = Math.max(...data.cells.map(cell => cell.median));
  return <div className="reuse-benchmark-distribution reuse-benchmark-heatmap">
    <h3>{data.attribute} and condition</h3>
    <p>Cell values are median asking prices; each shown cell has at least two observations. Empty cells have insufficient evidence.</p>
    <div className="reuse-benchmark-heatmap__scroll"><table><thead><tr><th scope="col">Specification</th>
      {conditions.map(condition => <th key={condition} scope="col">{condition}</th>)}
    </tr></thead><tbody>{specifications.map(specification => <tr key={specification}>
      <th scope="row">{specification}</th>{conditions.map(condition => {
        const cell = data.cells.find(entry => entry.specification === specification && entry.condition === condition);
        return <td key={condition} style={{ backgroundColor: heatmapBackground(cell?.median??null,highest) }}
          title={cell ? `${specification}, ${condition}: ${money.format(cell.median)} from ${cell.count} listings` : "Insufficient observations"}>
          {cell ? <mark className="heatmap-value">{money.format(cell.median)}<small>n={cell.count}</small></mark> : "—"}
        </td>;
      })}</tr>)}</tbody></table></div>
  </div>;
}

function MarketAskingTrend({ points }: { points: Extract<ReuseBenchmarkResult,
  { status: "available" }>["historicalTrend"] }) {
  const min = Math.min(...points.map(point => point.q1));
  const max = Math.max(...points.map(point => point.q3));
  const x = (index: number) => 28 + index / Math.max(1, points.length - 1) * 544;
  const y = (value: number) => 145 - (value - min) / Math.max(1, max - min) * 110;
  const median = points.map((point, index) => `${x(index)},${y(point.median)}`).join(" ");
  const band = points.map((point, index) => `${x(index)},${y(point.q3)}`).join(" ") + " " +
    [...points].reverse().map((point, index) => `${x(points.length - index - 1)},${y(point.q1)}`).join(" ");
  return <div className="reuse-benchmark-distribution reuse-benchmark-market-trend">
    <h3>Recorded comparable asking-price history</h3>
    <p>Monthly medians use actual persisted price-history entries, one latest recorded price per listing per month. The shaded band is Q1–Q3; each month has at least five listings.</p>
    <svg viewBox="0 0 600 180" role="img" aria-label="Monthly recorded comparable asking-price medians and quartile band">
      <line x1="28" x2="572" y1="145" y2="145" stroke="var(--text-secondary)" />
      <polygon points={band} fill="var(--text-secondary)" />
      <polyline points={median} fill="none" stroke="var(--text-secondary)" strokeWidth="3" />
      {points.map((point, index) => <circle key={point.month} cx={x(index)} cy={y(point.median)} r="5" fill="var(--text-secondary)">
        <title>{point.month}: median {money.format(point.median)} from {point.count} listings; middle 50% {money.format(point.q1)}–{money.format(point.q3)}</title>
      </circle>)}
      <text x="28" y="171" fontSize="12" fill="var(--text-secondary)">{points[0].month}</text>
      <text x="572" y="171" textAnchor="end" fontSize="12" fill="var(--text-secondary)">{points.at(-1)!.month}</text>
    </svg>
  </div>;
}

function PairedSaleComparison({ groups, correlation }: { groups: Extract<ReuseBenchmarkResult,
  { status: "available" }>["pairedComparison"]; correlation: number | null }) {
  const max = Math.max(...groups.flatMap(group => [group.medianOriginalAsking, group.medianCompletedPrice])) * 1.1;
  const x = (value: number) => 42 + value / max * 500;
  const y = (value: number) => 160 - value / max * 125;
  return <div className="reuse-benchmark-distribution reuse-benchmark-paired">
    <h3>Original asking versus completed merchandise price</h3>
    <p>Each point is a privacy-safe subgroup median from at least ten completed sales, not an individual transaction. The diagonal means equal prices.</p>
    <svg viewBox="0 0 600 200" role="img" aria-label="Aggregate direct and negotiated sale price comparison">
      <line x1="42" x2="542" y1="160" y2="160" stroke="var(--text-secondary)" />
      <line x1="42" x2="42" y1="35" y2="160" stroke="var(--text-secondary)" />
      <line x1={x(0)} x2={x(max)} y1={y(0)} y2={y(max)} stroke="var(--text-secondary)" strokeDasharray="6 5" />
      {groups.map(group => <circle key={group.kind} cx={x(group.medianOriginalAsking)} cy={y(group.medianCompletedPrice)}
        r="9" fill={group.kind === "negotiated" ? "var(--chart-2)" : "var(--chart-1)"}>
        <title>{group.kind}: median ask {money.format(group.medianOriginalAsking)}, median completed price {money.format(group.medianCompletedPrice)}, n={group.count}</title>
      </circle>)}
      <text x="542" y="187" textAnchor="end" fontSize="12" fill="var(--text-secondary)">Original ask →</text>
      <text x="47" y="28" fontSize="12" fill="var(--text-secondary)">Completed price ↑</text>
    </svg>
    <dl>{groups.map(group => <div key={group.kind}><dt>{group.kind === "direct" ? "Direct" : "Negotiated"} sales · n={group.count}</dt>
      <dd>Median difference {money.format(group.medianDifference)} ({group.medianPercentageDifference.toFixed(1)}%)</dd></div>)}</dl>
    <p>{correlation === null ? "Correlation is not reported without at least 20 varied paired sales." : `Paired price correlation: ${correlation.toFixed(2)} from the eligible completed cohort.`} A past negotiated difference is not a guaranteed future discount.</p>
  </div>;
}
