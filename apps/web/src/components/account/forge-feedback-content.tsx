import {RatingStars} from "@/components/system/star-rating";
import type { FeedbackTab, TaskFeedbackPage } from "@/services/task-feedback-api";

const date = new Intl.DateTimeFormat("en-PK", { dateStyle: "medium", timeStyle: "short" });
const labels: Record<string,string> = { pending: "Awaiting moderation", published: "Published", hidden: "Hidden by moderation", removed: "Removed by moderation" };

export function ForgeFeedbackContent({ data, tab, loading, error, onRetry }: {
  data: TaskFeedbackPage | null; tab: FeedbackTab; loading: boolean; error: string; onRetry: () => void;
}) {
  if(loading)return <p role="status">Loading FORGE feedback...</p>;
  if(error)return <p className="field-error" role="alert">{error} <button type="button" onClick={onRetry}>Retry feedback</button></p>;
  if(!data)return null;
  // The API is authoritative; also avoid rendering unexpected unpublished peer content.
  const items=tab==="received"?data.items.filter(item=>item.status==="published"):data.items;
  return <section aria-label="FORGE feedback">
    {tab==="received"&&data.counts.awaitingPublication>0&&<p className="reviews-boundary">Received feedback is awaiting moderation. Its rating and comment will appear after publication.</p>}
    {!items.length&&<section className="account-record-empty reviews-empty"><h2>{tab==="pending"?"No tasks awaiting your feedback":tab==="submitted"?"No FORGE feedback submitted yet":"No published FORGE feedback received yet"}</h2><p>{tab==="pending"?"Feedback becomes available after an eligible assignment is completed.":"Feedback remains associated with its completed task. Valid FORGE participant feedback is published directly."}</p></section>}
    <div className="forge-feedback-list">{items.map(item=><article key={item.id}>
      <h2>{item.taskTitle}</h2>
      {tab!=="pending"&&<>
        <p><strong>{tab==="submitted"?"You":item.authorName||"Assignment participant"}</strong>
          {item.createdAt&&<> · <time dateTime={item.createdAt}>{date.format(new Date(item.createdAt))}</time></>}
        </p>
        <p>{item.rating==null?"Written feedback":<RatingStars value={item.rating}/>} · {labels[item.status||""]||"Unavailable"}</p><p>{item.comment}</p>
      </>}
      <a className="button button--secondary" href={`/dashboard/tasks/work/${encodeURIComponent(item.taskId)}${tab==="pending"?"#workroom-feedback":""}`}>{tab==="pending"?"Leave task feedback":"View task workroom"}</a>
    </article>)}</div>
  </section>;
}
