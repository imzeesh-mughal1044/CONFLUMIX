"use client";
import {useEffect, useState} from "react";
import Link from "next/link";
import {accountRequest} from "@/services/account-api";
import {useAccountIdentityGuard} from "@/components/account/use-account-identity-guard";
import type {ForgeRole} from "@/services/forge-profile-api";
import {RatingOverview, RatingStars, type RatingOverviewData} from "@/components/system/star-rating";

export function ForgeRatingOverview({role}: {role: ForgeRole}) {
  const [data, setData] = useState<(RatingOverviewData & {publishedFeedback: {id: string; rating: number | null; comment: string | null; createdAt: string; taskTitle: string}[]}) | null>(null), [error, setError] = useState("");
  useAccountIdentityGuard(() => setData(null));
  useEffect(() => {
    const controller = new AbortController();
    void accountRequest<NonNullable<typeof data>>(`/api/tasks/profiles/studio/${role}`, {signal: controller.signal}).then(value => {if (!controller.signal.aborted) setData(value);}).catch(e => {if (!controller.signal.aborted) setError(e instanceof Error ? e.message : "Ratings unavailable.");});
    return () => controller.abort();
  }, [role]);
  return <section className="workroom-panel" aria-label={`${role} reputation`}><h2>{role === "publisher" ? "Publisher" : "Solver"} reputation</h2>
    {error ? <p role="alert">{error}</p> : !data ? <p role="status">Loading published reviews…</p> : <>
      <RatingOverview data={data}/>
      {(data.publishedFeedback ?? []).map(review => <article key={review.id}><h3>{review.taskTitle}</h3>{review.rating === null ? <span>Written feedback</span> : <RatingStars value={review.rating}/>}<p>{review.comment}</p><time dateTime={review.createdAt}>{new Date(review.createdAt).toLocaleDateString("en-PK")}</time></article>)}
      <Link href={`/dashboard/tasks/${role}/reviews`}>View all reviews</Link>
    </>}
  </section>;
}
