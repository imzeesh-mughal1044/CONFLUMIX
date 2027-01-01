"""TROVE commercial intelligence. Read-only authorized sources, no prediction.

Revenue is completed AND settled merchandise, after order discount allocation.
Orders with confirmed refunds are conservatively excluded: refund rows do not
reliably allocate money to products. No lifetime saves/carts or buyer attribution
are reconstructed from snapshots.
"""
from collections import Counter, defaultdict
from datetime import datetime
from decimal import Decimal, ROUND_FLOOR
import json
from typing import Any

import numpy as np
import pandas as pd
from pydantic import BaseModel, Field, model_validator
from .marketplace_intelligence import IntelligenceRequest, analyze_intelligence
from .intelligence_statistics import describe, period_change, temporal
from .geography import regional_distribution
from .seller_insights import COMPLETED, SETTLED, _money


class CommercialRequest(BaseModel):
    start: datetime
    end: datetime
    observedThrough: datetime
    filters: dict[str, str] = Field(default_factory=dict)
    products: list[dict[str, Any]] = Field(default_factory=list, max_length=2000)
    events: list[dict[str, Any]] = Field(default_factory=list, max_length=20000)
    collection: list[dict[str, Any]] = Field(default_factory=list, max_length=1)
    saves: list[dict[str, Any]] = Field(default_factory=list, max_length=20000)
    sales: list[dict[str, Any]] = Field(default_factory=list, max_length=50000)
    comparables: list[dict[str, Any]] = Field(default_factory=list, max_length=5000)

    @model_validator(mode="after")
    def dates(self):
        if any(d.tzinfo is None for d in (self.start, self.end, self.observedThrough)) or not 0 < (self.end-self.start).total_seconds() <= 366*86400:
            raise ValueError("Require bounded timezone-aware dates")
        if self.filters.get("frequency", "daily") not in {"daily", "weekly", "monthly"}:
            raise ValueError("Unsupported frequency")
        return self


def stamp(value):
    value = pd.to_datetime(value, utc=True, errors="coerce")
    return None if pd.isna(value) else value.to_pydatetime()


def unique(rows):
    return list({str(r["id"]): r for r in rows if r.get("id")}.values())


def signature(product):
    """Strict comparable identity, never infer model/package from title."""
    specs = product.get("specs") or {}
    if not isinstance(specs, dict):
        return None
    normalized = {str(k).strip().casefold(): v.strip().casefold() if isinstance(v, str) else v for k, v in specs.items()}
    if not all(normalized.get(k) for k in ("brand","model","unit","package_quantity")) or not product.get("category_id") or product.get("variants") or product.get("active_promotion"):
        return None
    # Full equal typed specification set preserves unit/package and variant distinctions.
    return product["category_id"], product.get("currency"), json.dumps(normalized, sort_keys=True, ensure_ascii=True)


def benchmark(product, candidates):
    key = signature(product)
    selected = _money(product.get("price"))
    peers = [float(p["price"]) for p in unique(candidates) if key and signature(p) == key and
             p.get("id") != product["id"] and _money(p.get("price")) is not None and Decimal(str(p["price"])) > 0]
    stats = describe(peers)
    result = {"status": "insufficient_data", "count": len(peers), "statistics": stats, "position": "Insufficient comparable products", "range": None,
              "criteria": "Other stores; same TROVE category, currency, brand, model and full typed specifications; no active variants or active store promotion; available published asking prices only. Minimum 5."}
    if len(peers) < 5 or selected is None:
        return result
    q1, median, q3 = np.quantile(peers, [.25, .5, .75])
    result.update(status="available", position="Below the typical asking-price range" if selected < Decimal(str(q1)) else "Above the typical asking-price range" if selected > Decimal(str(q3)) else "Within the typical asking-price range",
                  relativeDifference=float((selected-Decimal(str(median)))/Decimal(str(median))*100),
                  range={"label": "Comparable asking prices", "count": len(peers), "minimum": min(peers), "lower": float(q1), "median": float(median), "upper": float(q3), "maximum": max(peers), "selected": float(selected), "percentileLow": float(np.quantile(peers,.05)), "percentileHigh": float(np.quantile(peers,.95))})
    return result


def pareto(rows):
    eligible = sorted([r for r in rows if Decimal(str(r["revenue"])) > 0], key=lambda r: (-Decimal(str(r["revenue"])), r["id"]))
    total = sum((Decimal(str(r["revenue"])) for r in eligible), Decimal(0))
    cumulative = Decimal(0)
    groups = {}
    for r in eligible:
        value = Decimal(str(r["revenue"]))
        # Boundary-crossing product stays in the class it enters. Equal revenues
        # share the first tied product's class, independent of UUID ordering.
        if value not in groups:
            groups[value] = "A" if cumulative < total*Decimal(".8") else "B" if cumulative < total*Decimal(".95") else "C"
        cumulative += value
        r.update(revenueShare=float(value/total*100), cumulativePercentage=float(cumulative/total*100), abc=groups[value] if len(eligible)>=3 else "Insufficient data")
    return eligible


def analyze_commercial(payload: CommercialRequest):
    start, end, observed = payload.start, payload.end, min(payload.end, payload.observedThrough)
    prior_start = start-(end-start)
    collection = stamp(payload.collection[0].get("startedAt")) if payload.collection else None
    if collection is None:
        raise ValueError("Missing verified collection metadata")
    frequency = payload.filters.get("frequency", "daily")
    all_products = [p | {'status':'sold_out' if int(p.get('stock') or 0)<=0 else 'published'}
        if p.get('status') in {'published','sold_out'} else p for p in unique(payload.products)]
    selected = [p for p in all_products if (not payload.filters.get("productId") or str(p["id"]) == payload.filters["productId"]) and
                (not payload.filters.get("category") or p.get("category") == payload.filters["category"]) and
                (payload.filters.get("status", "all") == "all" or p.get("status") == payload.filters["status"]) and
                (not payload.filters.get("region") or p.get("region") == payload.filters["region"])]
    ids = {str(p["id"]) for p in selected}
    events = [r for r in unique(payload.events) if str(r.get("product_id")) in ids]
    def engagement(rows, entity="store"):
        result = analyze_intelligence(IntelligenceRequest(marketplace="trove", entityType="product", entityId=entity,
            start=start, end=end, observedThrough=payload.observedThrough, collectionStartedAt=collection, frequency=frequency,
            events=[{k:v for k,v in r.items() if k != "product_id"} for r in rows]), include_temporal=False)
        return result
    audience = engagement(events)
    current = [r for r in events if (d := stamp(r.get("occurredAt"))) and max(start,collection) <= d < observed]
    saves = [r for r in unique(payload.saves) if str(r.get("product_id")) in ids and (d := stamp(r.get("saved_at"))) and start <= d < observed]
    # Shared temporal utilities, metric-specific trends and unique viewers per bin.
    trend = {}
    for metric in ("impression", "listing_click", "detail_view", "unique_viewers", "retained_saves"):
        rows = [{"occurredAt": r["saved_at"]} for r in saves] if metric == "retained_saves" else [r for r in current if r["type"] == ("detail_view" if metric == "unique_viewers" else metric)]
        begin = max(start,collection) if metric != "retained_saves" else start
        values = temporal(rows,begin.isoformat(),observed.isoformat(),frequency=frequency) if observed>begin else {"points":[],"heatmap":[]}
        covered_hours={(h.day_of_week,h.hour) for h in pd.date_range(pd.Timestamp(begin).tz_convert('Asia/Karachi').floor('h'),
            (pd.Timestamp(observed)-pd.Timedelta(nanoseconds=1)).tz_convert('Asia/Karachi').floor('h'),freq='h')} if observed>begin else set()
        for cell in values['heatmap']:
            if (cell['day'],cell['hour']) not in covered_hours:cell['count']=None
        if metric == "unique_viewers":
            # A viewer may appear in several bins; sum of bin uniques is not period uniques.
            bins = defaultdict(set)
            for r in rows:
                local = pd.Timestamp(r["occurredAt"]).tz_convert("Asia/Karachi")
                key = local.normalize() if frequency=="daily" else (local-pd.Timedelta(days=local.weekday())).normalize() if frequency=="weekly" else local.normalize().replace(day=1)
                bins[key.date().isoformat()].add(r["visitor"])
            for point in values["points"]:
                point["count"] = len(bins[point["label"]])
            rolling = pd.Series([p["count"] for p in values["points"]],dtype=float).rolling(7,min_periods=7).mean()
            for i,p in enumerate(values["points"]):
                p["rollingAverage"] = None if pd.isna(rolling.iloc[i]) else float(rolling.iloc[i])
        # Seven-day mean requires seven FULL days, not seven weeks/months or a partial collection day.
        for i,point in enumerate(values["points"]):
            if frequency != "daily" or i<6 or pd.Timestamp(point["label"],tz="Asia/Karachi")-pd.Timedelta(days=6) < pd.Timestamp(begin) or pd.Timestamp(point["label"],tz="Asia/Karachi")+pd.Timedelta(days=1)>pd.Timestamp(observed):
                point["rollingAverage"] = None
        if audience["period"]["comparisonAvailable"] and frequency == "daily" and metric not in {"retained_saves","unique_viewers"}:
            old = [r for r in events if r["type"]==metric and prior_start <= stamp(r["occurredAt"]) < start]
            old_series = temporal(old,prior_start.isoformat(),start.isoformat(),frequency=frequency)["points"]
            for i,p in enumerate(values["points"]):
                p["previous"] = old_series[i]["count"] if i<len(old_series) else None
        trend[metric] = values

    source_sales=unique(payload.sales)
    order_lines=defaultdict(list)
    for r in source_sales:order_lines[str(r.get("order_id"))].append(r)
    allocated={}
    for lines in order_lines.values():
        subtotal=_money(lines[0].get("order_subtotal"));discount=_money(lines[0].get("discount_total"))
        amounts=[_money(r.get("subtotal")) for r in lines]
        if subtotal is None or discount is None or subtotal<=0 or discount>subtotal or any(a is None for a in amounts) or sum(amounts)!=subtotal:
            continue
        target=(subtotal-discount)*100
        if target!=target.to_integral_value():continue
        shares=[a/subtotal*target for a in amounts]
        floors=[s.to_integral_value(rounding=ROUND_FLOOR) for s in shares]
        remaining=int(target-sum(floors))
        for index in sorted(range(len(lines)),key=lambda i:(-(shares[i]-floors[i]),str(lines[i]['id'])))[:remaining]:floors[index]+=1
        for row,minor in zip(lines,floors):allocated[str(row['id'])]=minor/100
    sales = [r for r in source_sales if str(r.get("product_id")) in ids]
    def summarize_sales(lower, upper):
        eligible, orders, cancelled, return_units, completed_orders = [], set(), set(), 0, set()
        for r in sales:
            placed=stamp(r.get("placed_at"))
            if not placed or not lower<=placed<upper:
                continue
            orders.add(str(r.get("order_id")))
            if r.get("status")=="cancelled": cancelled.add(str(r.get("order_id")))
            if r.get("status") not in COMPLETED or not stamp(r.get("completed_at")):
                continue
            completed_orders.add(str(r.get("order_id")))
            return_units += max(0,int(r.get("returned_units") or 0))
            if r.get("payment_state") not in SETTLED or r.get("payment_record_state") != r.get("payment_state") or r.get("currency")!="PKR" or r.get("payment_currency")!="PKR":
                continue
            subtotal, discount, line, total = [_money(r.get(k)) for k in ("order_subtotal","discount_total","subtotal","order_total")]
            if any(v is None for v in (subtotal,discount,line,total)) or subtotal<=0 or discount>subtotal or line>subtotal or str(r['id']) not in allocated or r.get("amount_minor")!=total*100 or int(r.get("refund_minor") or 0)>0 or int(r.get("quantity") or 0)<=0:
                continue
            eligible.append(r | {"net": allocated[str(r['id'])], "net_units":max(0,int(r["quantity"])-int(r.get("returned_units") or 0))})
        value=sum((r["net"] for r in eligible),Decimal(0))
        paid_orders={str(r["order_id"]) for r in eligible}
        return {"completedOrders":len(completed_orders),"eligibleOrders":len(paid_orders),"orders":len(orders),"cancelledOrders":len(cancelled),"returnedUnits":return_units,
                "units":sum(r["net_units"] for r in eligible),"revenue":float(value.quantize(Decimal('.01'))),"averageOrderValue":float(value/len(paid_orders)) if paid_orders else None},eligible
    sales_now, eligible = summarize_sales(start,observed)
    sales_prior,_ = summarize_sales(prior_start,start)
    by_product=defaultdict(list)
    for r in eligible: by_product[str(r["product_id"])].append(r)
    product_rows=[]
    for p in selected:
        pid=str(p["id"]); own=engagement([r for r in events if str(r.get("product_id"))==pid],pid)
        rows=by_product[pid]; units=sum(r["net_units"] for r in rows)
        revenue=sum((r["net"] for r in rows),Decimal(0))
        published=stamp(p.get("published_at")); age=max(0,int((payload.observedThrough-published).total_seconds()//86400)) if published else None
        stock=max(0,int(p.get("stock") or 0)); available=stock if p.get("status")=="published" else 0
        retained=sum(str(s["product_id"])==pid for s in saves)
        own.pop("timeSeries",None); own.pop("insights",None)
        views=own["totals"]["detail_view"]
        coverage_start=max(start,published) if published else start
        coverage_days=max(0,(observed-coverage_start).total_seconds()/86400)
        coverage_units=sum(r['net_units'] for r in rows if stamp(r['placed_at'])>=coverage_start)
        coverage=float(Decimal(available)/(Decimal(coverage_units)/Decimal(str(coverage_days)))) if coverage_days>=7 and coverage_units>=3 and p.get('status') in {'published','sold_out'} else None
        product_rows.append({"id":pid,"title":p.get("title") or "Untitled product","category":p.get("category") or "Uncategorized","status":p.get("status"),"mediaId":p.get("media_id"),"price":p.get("price"),
            "stock":stock,"sellableStock":available,"reserved":int(p.get("reserved") or 0),"variants":p.get("variants") or [],"listingAge":age,"coverageDays":coverage,"eligibleUnits":units,"revenue":float(revenue.quantize(Decimal('.01'))),
            "currentSaves":int(p.get("current_saves") or 0),"retainedSaves":retained,"currentCartLines":int(p.get("current_cart_lines") or 0),"engagement":own,
            "saveViewRatio":retained/views*100 if views else None,"segment":"Insufficient data","pricing":benchmark(p,payload.comparables),"region":p.get("region")})
    # Category-cohort medians; no universal or ML clusters. Equal-valued cohorts have no separation.
    thresholds=[]
    for category in sorted({p["category"] for p in product_rows}):
        peers=[p for p in product_rows if p["category"]==category and p["engagement"]["totals"]["detail_view"]>=30 and p["saveViewRatio"] is not None]
        if len(peers)<4 or len({p["saveViewRatio"] for p in peers})<2 or len({p["engagement"]["totals"]["detail_view"] for p in peers})<2:
            continue
        x=float(np.median([p["engagement"]["totals"]["detail_view"] for p in peers])); y=float(np.median([p["saveViewRatio"] for p in peers]))
        thresholds.append({"category":category,"viewsMedian":x,"saveRatioMedian":y,"products":len(peers)})
        for p in peers:
            high_x=p["engagement"]["totals"]["detail_view"]>=x; high_y=p["saveViewRatio"]>=y
            p["segment"]="Top performers" if high_x and high_y else "Hidden gems" if high_y else "Needs attention" if high_x else "Low engagement"
    ranked=pareto(product_rows)
    for p in product_rows:
        p.setdefault("abc","No eligible revenue")
    ages=[{"label":label,"count":sum(p["listingAge"] is not None and low<=p["listingAge"]<=high for p in product_rows)} for label,low,high in [("0–7 days",0,7),("8–30 days",8,30),("31–60 days",31,60),("61–90 days",61,90),("Over 90 days",91,1000000)]]
    categories=[]
    for category in sorted({p["category"] for p in product_rows}):
        ps=[p for p in product_rows if p["category"]==category]; active=sum(p["status"]=="published" and p["sellableStock"]>0 for p in ps)
        views=sum(p["engagement"]["totals"]["detail_view"] for p in ps)
        pids={p["id"] for p in ps}
        categories.append({"label":category,"activeProducts":active,"impressions":sum(p["engagement"]["totals"]["impression"] for p in ps),"count":views,"saves":sum(p["retainedSaves"] for p in ps),"units":sum(p["eligibleUnits"] for p in ps),"revenue":sum(p["revenue"] for p in ps),"viewsPerActiveProduct":views/active if active else None,
                           "completedPurchases":len({str(r["order_id"]) for r in eligible if str(r["product_id"]) in pids}),"engagementShare":views/audience["totals"]["detail_view"]*100 if audience["totals"]["detail_view"] else None,
                           "revenueShare":sum(p["revenue"] for p in ps)/sales_now["revenue"]*100 if sales_now["revenue"] else None})
    geo=regional_distribution([{"locationId":p.get("location_id"),"label":p.get("region"),"level":"city"} for p in selected if p.get("status")=="published" and int(p.get("stock") or 0)>0],location_kind="listing")
    sales_rows=[{"occurredAt":r["placed_at"]} for r in {str(r["order_id"]):r for r in eligible}.values()]
    sales_series=temporal(sales_rows,start.isoformat(),observed.isoformat(),frequency=frequency) if observed>start else {"points":[]}
    commercial_trends={}
    for metric in ("revenue","units"):
        points=[]
        for point in sales_series["points"]:
            local=pd.Timestamp(point["label"],tz="Asia/Karachi")
            finish=local+pd.Timedelta(days=1 if frequency=="daily" else 7) if frequency!="monthly" else local+pd.offsets.MonthBegin(1)
            rows=[r for r in eligible if local<=pd.Timestamp(r["placed_at"])<finish]
            value=float(sum((r["net"] for r in rows),Decimal(0))) if metric=="revenue" else sum(r["net_units"] for r in rows)
            points.append({"label":point["label"],"count":value,"rollingAverage":None})
        averages=pd.Series([p["count"] for p in points],dtype=float).rolling(7,min_periods=7).mean()
        for i,point in enumerate(points):
            if frequency=="daily" and i>=6 and pd.Timestamp(point["label"],tz="Asia/Karachi")-pd.Timedelta(days=6)>=pd.Timestamp(start) and pd.Timestamp(point["label"],tz="Asia/Karachi")+pd.Timedelta(days=1)<=pd.Timestamp(observed):
                point["rollingAverage"]=float(averages.iloc[i])
        commercial_trends[metric]=points
    for point in sales_series["points"]:
        if frequency!="daily" or pd.Timestamp(point["label"],tz="Asia/Karachi")+pd.Timedelta(days=1)>pd.Timestamp(observed):point["rollingAverage"]=None
    insights=list(audience["insights"])
    def insight(rule,title,message,count,metrics,suggestion):
        rule_id='.'.join(rule.split('.')[:2])
        if not rule_id.endswith('-v1'):rule_id+='-v1'
        insights.append({"id":rule,"ruleId":rule_id,"title":title,"message":message,"observationCount":count,"supportingMetrics":metrics,"baseline":None,"reportingPeriod":audience["period"],"suggestion":suggestion})
    if len(ranked)>=3 and ranked[0]["revenueShare"]>=50:
        insight("trove.revenue-concentration-50-v1","Revenue is concentrated",f"{ranked[0]['title']} contributes {ranked[0]['revenueShare']:.1f}% of eligible merchandise revenue.",sales_now["eligibleOrders"],{"share":ranked[0]["revenueShare"],"minimumProducts":3,"threshold":50},"Review availability of the leading product; concentration is descriptive, not a forecast.")
    quiet=[p for p in product_rows if p["sellableStock"]>0 and p["eligibleUnits"]==0]
    if quiet:
        insight("trove.stock-no-sales-v1","Available stock without eligible sales",f"{len(quiet)} products have sellable stock and no eligible completed, settled units in this period.",len(quiet),{"products":len(quiet),"minimum":1},"Review listing presentation, asking prices and availability. This does not establish why sales were absent.")
    for p in product_rows[:200]:
        counts=p['engagement']['totals'];ctr=p['engagement']['ctr']['value']
        if counts['impression']>=30 and ctr is not None and ctr<2:
            insight(f"trove.visibility-clicks.{p['id']}","Visibility with limited linked clicks",f"{p['title']}: {counts['impression']} impressions and {ctr:.1f}% linked CTR in this period.",counts['impression'],{'impressions':counts['impression'],'ctr':ctr,'minimum':30,'thresholdPercent':2},"Review product imagery, title and asking price; the observed relationship does not establish a cause.")
        if p['coverageDays'] is not None and p['coverageDays']<7:
            insight(f"trove.coverage.{p['id']}","Limited stock relative to recorded sales",f"{p['title']}: approximately {p['coverageDays']:.1f} days at the observed historical run rate.",p['eligibleUnits'],{'coverageDays':p['coverageDays'],'minimumDays':7,'minimumUnits':3,'thresholdDays':7},"Review available stock and supplier lead time. Future sales may differ.")
        if p['pricing']['status']=='available' and p['pricing']['position']!='Within the typical asking-price range':
            insight(f"trove.pricing.{p['id']}",p['pricing']['position'],f"{p['title']}: {p['pricing']['relativeDifference']:.1f}% relative to the comparable asking-price median.",p['pricing']['count'],{'difference':p['pricing']['relativeDifference'],'minimum':5},"Review the documented comparable specifications; observed asking prices do not establish an optimal selling price.")
    if len(current)>=30:
        cells=[c for c in trend["detail_view"]["heatmap"] if c['count'] is not None]
        peak=max(cells,key=lambda c:c["count"],default=None)
        if peak and peak["count"]>=5:
            insight("trove.peak-activity-v1","Observed peak viewing period",f"Most detail views occurred on {['Monday','Tuesday','Wednesday','Thursday','Friday','Saturday','Sunday'][peak['day']]} at {peak['hour']}:00 Asia/Karachi ({peak['count']} views).",len(current),peak|{"minimumEvents":30,"minimumCell":5},"Use this observed activity as context; publishing time does not guarantee sales.")
    return {"status":"available" if selected else "zero_activity","period":audience["period"],"audience":audience,"trends":trend,"products":product_rows,
        "options":{"historyStartedAt":min([d for p in all_products if (d:=stamp(p.get("created_at")))]+[start]).isoformat(),"products":[{"id":p["id"],"title":p["title"]} for p in all_products],"categories":sorted({p.get("category") or "Uncategorized" for p in all_products}),"regions":sorted({p["region"] for p in all_products if p.get("region")})},
        "sales":sales_now,"salesComparison":{k:period_change(sales_now[k],sales_prior[k]) if payload.observedThrough>=end else {"status":"insufficient_data","percentage":None,"absolute":None} for k in ("revenue","units","completedOrders")},
        "salesTrend":sales_series,"commercialTrends":commercial_trends,"retainedSaves":len(saves),"currentSaves":sum(p["currentSaves"] for p in product_rows),"currentCartLines":sum(p["currentCartLines"] for p in product_rows),
        "matrix":{"thresholds":thresholds,"metric":"Retained period saves / period detail views (%) — independent activity ratio, not purchase conversion","minimumViews":30,"minimumPeers":4},
        "ageing":ages,"pareto":[{"id":p["id"],"label":p["title"],"count":p["revenue"],"cumulativePercentage":p["cumulativePercentage"],"share":p["revenueShare"],"abc":p["abc"]} for p in ranked],
        "categories":categories,"geography":geo,"insights":insights,
        "limitations":{"saveEvents":"Complete save history is unavailable after unsave. Retained saves use saved_at and omit removed saves; they are not lifetime successful save events.",
          "cart":"Current cart lines are a snapshot, not add-to-cart events. Removed and checked-out lines are not retained.","conversion":"No reliable visitor-to-cart/order attribution. Activity stages are independent; purchase conversion is unavailable.",
          "revenue":"PKR completed and settled merchandise, excluding shipping and HAVEN contributions; proportional order discounts. Entire confirmed-refund orders excluded because product allocation is unavailable. Revenue is not profit. Cohort uses order placement date, current lifecycle status.",
          "inventory":"Listing age uses publication date; no stock receipt history. Stock already excludes reserved quantities; do not subtract reservations twice. Coverage requires 7 observed days and 3 eligible net units; historical run rate, not forecast.",
          "pricing":"Strict typed brand/model and all specifications. Missing identity, variants, promotions or fewer than five other-store comparables yield insufficient data; no title inference or price changes.",
          "geography":"Current available listing city, minimum 5 listings per cell. Not audience location or buyer delivery geography; private addresses are not read.",
          "comparison":"Equal-length previous local-calendar period; percentage unavailable on zero baseline or incomplete coverage. Today is partial; no previous comparison until the selected end is fully observed."}}
