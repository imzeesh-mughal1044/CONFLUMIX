import {GeographicLink as Link} from "@/components/system/geographic-link";
import {Icon} from "./icons";
import {categoryIconName,type CategoryMode} from "./category-icon-map";
import "./category-card.css";



export function CategoryCard({mode,id,slug,name,count,noun,href}:{mode:CategoryMode;id?:string;slug?:string;name:string;count?:number|null;noun:"products"|"listings"|"tasks"|"needs";href:string}){
 const icon=categoryIconName(mode,{id,slug,name});
 const known=count!=null&&Number.isSafeInteger(count)&&count>=0;
 return <Link className={`public-category-card public-category-card--${mode}`} href={href}>
  <span className="public-category-card__icon"><Icon name={icon} size={26} data-category-icon={icon}/></span>
  <span className="public-category-card__copy"><strong>{name}</strong><small>{known?`${new Intl.NumberFormat("en-PK").format(count)} ${count===1?noun.slice(0,-1):noun}`:"Count unavailable"}</small></span>

 </Link>;
}
