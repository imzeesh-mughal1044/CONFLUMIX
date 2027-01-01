import {RatingStars} from "@/components/system/star-rating";
import type { WorkroomContext } from "@/services/task-execution-api";

const date = new Intl.DateTimeFormat("en-PK", { dateStyle: "medium", timeStyle: "short" });
const statuses: Record<string,string> = { pending: "Awaiting moderation", published: "Published", hidden: "Hidden by moderation", removed: "Removed by moderation" };

export function TaskFeedbackPanel({ reviews, pendingReceivedCount, children }: {
  reviews: WorkroomContext["reviews"];
  pendingReceivedCount: number;
  children?: React.ReactNode;
}) {
  const received = reviews.filter(review => !review.isOwn && review.status === "published");
  const own = reviews.filter(review => review.isOwn);
  const renderReview = (review: WorkroomContext["reviews"][number]) => <article key={review.id}>
    <p><strong>{review.isOwn ? "You" : review.authorName || "Assignment participant"}</strong> · <time dateTime={review.createdAt}>{date.format(new Date(review.createdAt))}</time></p>
    <p>{review.rating===null?"Written feedback":<RatingStars value={review.rating}/>} · {statuses[review.status] || "Unavailable"}</p><p>{review.comment}</p>
  </article>;
  return <section id="workroom-feedback" className="workroom-panel" aria-labelledby="workroom-feedback-title">
    <h2 id="workroom-feedback-title">Task feedback</h2>
    <h3>Received feedback</h3>
    {received.length ? received.map(renderReview) : <p>No published feedback has been received for this assignment yet.</p>}
    {pendingReceivedCount > 0 && <p className="workroom-callout">Received feedback is awaiting moderation. Its rating and comment will appear here after publication.</p>}
    <h3>Your feedback</h3>
    {own.length ? own.map(renderReview) : children}
    <p>Valid FORGE participant feedback is published immediately after submission.</p>
  </section>;
}
