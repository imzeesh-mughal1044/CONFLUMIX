"use client";

import {useId, useState} from "react";

const descriptions = ["Poor", "Fair", "Good", "Very Good", "Excellent"];

/** Fractional fill reflects the unrounded persisted average. */
export function RatingStars({value, count, emptyLabel = "No reviews yet"}: {value: number | null; count?: number; emptyLabel?: string}) {
  if (value === null || !Number.isFinite(value) || count === 0) return <span className="rating-display" role="img" aria-label={emptyLabel}><span className="rating-stars" aria-hidden="true">☆☆☆☆☆</span><span aria-hidden="true">{emptyLabel}</span></span>;
  return <span className="rating-display" role="img" aria-label={`${value.toFixed(1)} out of 5 stars${count === undefined ? "" : ` from ${count} ratings`}`}>
    <span className="rating-stars" aria-hidden="true">{[1,2,3,4,5].map(star => <span className="rating-star" key={star}>☆<span style={{width: `${Math.max(0, Math.min(1, value - star + 1)) * 100}%`}}>★</span></span>)}</span>
    <span className="rating-value" aria-hidden="true">{value.toFixed(1)} / 5</span>{count !== undefined && <span className="rating-count" aria-hidden="true">({count} ratings)</span>}
  </span>;
}

/** Native radio inputs provide arrow-key navigation, touch and form semantics. */
export function StarRatingInput({value, onChange, disabled = false, required = false, label = "Rating"}: {
  value: number; onChange: (value: number) => void; disabled?: boolean; required?: boolean; label?: string;
}) {
  const id = useId(), [hover, setHover] = useState(0), active = hover || value;
  return <fieldset className="star-input" disabled={disabled} aria-describedby={`${id}-description`}>
    <legend>{label}{required ? " *" : " (optional)"}</legend>
    <div className="star-input__choices" data-preview={hover > 0 && hover !== value} onPointerLeave={() => setHover(0)}>{descriptions.map((description, index) => <label key={description} onPointerEnter={event => {if (!disabled && event.pointerType !== "touch") setHover(index + 1);}}>
      <input type="radio" name={id} value={index + 1} required={required} checked={value === index + 1} onChange={() => onChange(index + 1)} aria-label={`${index + 1} ${index === 0 ? "star" : "stars"}: ${description}`}/>
      <span aria-hidden="true" className={index < active ? "is-filled" : ""}>{index < active ? "★" : "☆"}</span>
    </label>)}</div>
    <p id={`${id}-description`} role="status">{hover && hover !== value ? `Preview: ${descriptions[hover - 1]}${value ? ` · Selected: ${descriptions[value - 1]}` : ""}` : active ? descriptions[active - 1] : "Choose from one to five stars"}</p>
    {!required && value > 0 && <button type="button" onClick={() => onChange(0)}>Clear rating</button>}
  </fieldset>;
}

export type RatingOverviewData = {averageRating: number | null; ratingCount: number; reviewCount?: number; ratingDistribution: {label: string; value: number}[]};
export function RatingOverview({data}: {data: RatingOverviewData}) {
  return <section className="rating-overview" aria-label="Rating overview"><h2>Rating overview</h2>
    <RatingStars value={data.averageRating} count={data.ratingCount} emptyLabel={data.reviewCount ? "No star ratings yet" : "No reviews yet"}/>
    <p>{data.reviewCount ?? data.ratingCount} published reviews · {data.ratingCount} star ratings</p>
    {[5,4,3,2,1].map(stars => {const count = data.ratingDistribution.find(row => Number(row.label) === stars)?.value ?? 0; return <div className="rating-distribution" key={stars}>
      <span>{stars} {stars === 1 ? "star" : "stars"}</span><meter min={0} max={Math.max(1, data.ratingCount)} value={count} aria-label={`${stars} star reviews: ${count}`}/><span>{count}</span>
    </div>;})}
  </section>;
}
