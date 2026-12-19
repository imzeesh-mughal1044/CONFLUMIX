import Link from "next/link";
import type {AccountReview,ReviewRole} from "@/services/account-api";

const roleNames:Record<ReviewRole,string>={publisher:'Publisher',solver:'Solver',buyer:'Buyer',seller:'Seller'};
function roleName(role:ReviewRole|null|undefined){return role&&typeof roleNames[role]==='string'?roleNames[role]:null}
export function reviewHeading(review:AccountReview){
 const received=review.direction==='received',pending=review.direction==='pending';
 const role=received?review.author_role:review.recipient_role;
 const appropriate=review.mode==='forge'?(role==='publisher'||role==='solver'):
  (review.mode==='trove'||review.mode==='reuse')&&(role==='buyer'||role==='seller');
 const prefix=review.mode==='trove'||review.mode==='reuse'?'Product Review':'Review';
 const action=pending?'Pending':received?'Received':'Given';
 return `${prefix} ${action}${appropriate?` ${pending?'for':received?'from':'to'} ${roleName(role)}`:''}`;
}
function contextTitle(review:AccountReview){
 const legacy=!('author_role'in review)&&(review.title==='Participant feedback'||review.title==='Product / purchase review');
 return !legacy&&review.title?.trim()?review.title:null;
}
export function AccountReviewCard({review,marketplace,dateLabel}:{review:AccountReview;marketplace:string;dateLabel:string}){
 const pending=review.direction==='pending',received=review.direction==='received';
 const role=roleName(received?review.author_role:review.recipient_role);
 const legacyAuthor=review.author==='Participant'||review.author==='Your feedback'?null:review.author;
 const author='author_name'in review?review.author_name:legacyAuthor;
 const name=(received?author:review.recipient_name)?.trim();
 const rating=review.rating!==null&&Number.isInteger(review.rating)&&review.rating>=1&&review.rating<=5?review.rating:null;
 const context=review.mode==='forge'?'Task':review.mode==='trove'||review.mode==='reuse'?'Purchased item':'Associated record';
 return <article className="account-record-card account-record-card--text account-review-card">
  <div className="account-record-mode" aria-hidden="true">{marketplace.slice(0,2)}</div>
  <div className="account-record-card__main">
   <div className="account-record-card__top"><span>{marketplace}</span><b>{review.status.replaceAll('_',' ')}</b></div>
   <h2>{reviewHeading(review)}</h2>
   <p className="account-review-context"><span>{context}</span><strong>{contextTitle(review)??`${context} title unavailable`}</strong></p>
   <p className="account-review-person"><span>{received?'Reviewer':'Recipient'}{role?` · ${role}`:''}</span><strong>{name||'Name unavailable'}</strong></p>
   {review.mode==='forge'&&!role&&<p>Assignment role unavailable.</p>}
   {pending?<p className="account-review-unrated">No review submitted yet.</p>:rating!==null?
    <div className="account-review-rating" role="img" aria-label={`${rating} out of 5 stars`}><span aria-hidden="true">{'★'.repeat(rating)}{'☆'.repeat(5-rating)}</span><strong aria-hidden="true">{rating} / 5</strong></div>:
    <p className="account-review-unrated">No rating recorded.</p>}
   {!pending&&review.comment?.trim()&&<blockquote className="account-review-comment">{review.comment}</blockquote>}
   <p className="account-review-date">{pending?'Eligible since':'Reviewed'}: {review.occurred_at?<time dateTime={review.occurred_at}>{dateLabel}</time>:dateLabel}</p>
   {pending&&<p className="account-review-guidance">{review.required?'Publisher rating required by the FORGE completion workflow.':'Feedback is optional.'}</p>}
   <div className="account-record-actions"><Link href={review.href}>{pending?'Continue existing feedback workflow':'View original record'}</Link></div>
  </div>
 </article>;
}
