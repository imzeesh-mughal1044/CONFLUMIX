"""Isolated analytical fixtures. Never sent to marketplace event ingestion."""
from datetime import datetime, timezone
from copy import deepcopy
import pytest
from src.trove_commercial import CommercialRequest, analyze_commercial, benchmark, pareto, signature


def request(**changes):
    values=dict(start=datetime(2026,12,1,tzinfo=timezone.utc),end=datetime(2026,12,11,tzinfo=timezone.utc),observedThrough=datetime(2026,12,12,tzinfo=timezone.utc),
        collection=[{"startedAt":"2026-10-01T00:00:00Z"}],products=[dict(id="p",title="Fixture phone",category="Phones",category_id="cat",currency="PKR",price=100,stock=10,status="published",created_at="2026-10-01T00:00:00Z",published_at="2026-11-01T00:00:00Z",specs={"brand":"A","model":"M","unit":"piece","package_quantity":1})])
    values.update(changes)
    return CommercialRequest(**values)


def sale(**changes):
    values=dict(id="line",product_id="p",order_id="o",quantity=4,unit_price=100,subtotal=400,status="completed",placed_at="2026-12-02T00:00:00Z",completed_at="2026-12-03T00:00:00Z",discount_total=40,order_subtotal=400,payment_state="offline_recorded",payment_record_state="offline_recorded",currency="PKR",payment_currency="PKR",amount_minor=38000,order_total=380,refund_minor=0,returned_units=1)
    values.update(changes)
    return values


def event(i,kind="detail_view",visitor="v",**changes):
    values=dict(id=str(i),product_id="p",type=kind,occurredAt="2026-12-02T00:00:00Z",visitor=visitor,source="search",impressionId=None)
    values.update(changes)
    return values


def test_zero_is_not_missing_conversion():
    result=analyze_commercial(request())
    assert result["audience"]["totals"]["detail_view"]==0
    assert result["audience"]["ctr"]["value"] is None
    assert result["products"][0]["coverageDays"] is None
    assert result["pareto"]==[]
    assert result["products"][0]["abc"]=="No eligible revenue"


def test_available_status_matches_existing_inventory_semantics():
    p=request().products[0]|{'stock':0,'status':'published'}
    assert analyze_commercial(request(products=[p],filters={'status':'sold_out'}))['products'][0]['status']=='sold_out'
    assert analyze_commercial(request(products=[p],filters={'status':'published'}))['products']==[]


def test_linked_ctr_and_unique_across_products():
    products=request().products+[request().products[0]|{"id":"p2"}]
    events=[event('i','impression'),event('c','listing_click',impressionId='i'),event('v'),event('v2',product_id='p2'),event('direct','detail_view',source='direct')]
    result=analyze_commercial(request(products=products,events=events))
    assert result["audience"]["ctr"]["value"]==100
    assert result["audience"]["uniqueIdentifiableViewers"]==1
    assert sum(p["engagement"]["uniqueIdentifiableViewers"] for p in result["products"])==2


def test_duplicate_events_filtered():
    result=analyze_commercial(request(events=[event('v'),event('v'),event('old',occurredAt='2020-01-01T00:00:00Z')]))
    assert result["audience"]["totals"]["detail_view"]==1


def test_revenue_discount_shipping_and_coverage():
    result=analyze_commercial(request(sales=[sale()]))
    assert result["sales"]["revenue"]==360 # 400 less 40 merchandise discount; shipping 20 excluded
    assert result["sales"]["units"]==3
    assert result["products"][0]["coverageDays"]==pytest.approx(10/(3/10))
    assert result["products"][0]["listingAge"]==41
    recent=request().products[0]|{'published_at':'2026-12-10T00:00:00Z'}
    assert analyze_commercial(request(products=[recent],sales=[sale()]))['products'][0]['coverageDays'] is None


@pytest.mark.parametrize('changes',[{'status':'cancelled'},{'payment_state':'pending_sandbox'},{'refund_minor':100},{'amount_minor':1},{'currency':'USD'},{'completed_at':None},{'discount_total':401},{'quantity':0}])
def test_ineligible_revenue(changes):
    result=analyze_commercial(request(sales=[sale(**changes)]))
    assert result["sales"]["revenue"]==0


def test_retained_saves_current_count_and_filter():
    p=request().products[0]|{'current_saves':4,'current_cart_lines':2}
    result=analyze_commercial(request(products=[p],saves=[dict(id='s',product_id='p',saved_at='2026-12-02T00:00:00Z')]))
    assert result['retainedSaves']==1 and result['currentSaves']==4 and result['currentCartLines']==2
    assert analyze_commercial(request(filters={'category':'Other'}))['products']==[]


def test_strict_price_cohort_and_quartiles():
    p=request().products[0]
    peers=[p|{'id':f'peer{i}','price':price} for i,price in enumerate([80,90,100,110,120])]
    result=benchmark(p,peers)
    assert result['status']=='available' and result['range']['lower']==90 and result['range']['upper']==110
    assert result['relativeDifference']==0
    assert benchmark(p,peers[:4])['status']=='insufficient_data'
    assert signature(p|{'specs':{'brand':'A','model':'M'}}) is None
    assert signature(p|{'variants':[{'id':'v'}]}) is None
    assert signature(p|{'active_promotion':True}) is None
    assert benchmark(p,[r|{'specs':p['specs']|{'package_quantity':2}} for r in peers])['count']==0
    assert benchmark(p,[r|{'currency':'USD'} for r in peers])['count']==0


def test_pareto_crossing_and_equal_values():
    rows=[dict(id=str(i),revenue=v) for i,v in enumerate([80,10,10,0])]
    result=pareto(rows)
    assert [r['abc'] for r in result]==['A','B','B']
    assert result[-1]['cumulativePercentage']==100
    assert pareto([dict(id='a',revenue=90),dict(id='b',revenue=5),dict(id='c',revenue=5)])[0]['abc']=='A'


def test_rolling_coverage_and_zero_baseline():
    result=analyze_commercial(request(events=[event('v')]))
    assert result['trends']['detail_view']['points'][5]['rollingAverage'] is None
    assert result['trends']['detail_view']['points'][6]['rollingAverage'] is None # 05:00 first local day is partial
    assert result['trends']['detail_view']['points'][7]['rollingAverage']==pytest.approx(1/7)
    assert result['audience']['comparison']['detail_view']['percentage'] is None
    weekly=analyze_commercial(request(filters={'frequency':'weekly'}))
    assert all(p['rollingAverage'] is None for p in weekly['trends']['detail_view']['points'])


def test_prospective_only_and_partial_comparison():
    result=analyze_commercial(request(collection=[{'startedAt':'2026-12-03T12:00:00Z'}],events=[event('v')]))
    assert result['audience']['totals']['detail_view']==0
    assert result['trends']['detail_view']['points'][0]['label']=='2026-12-03'
    assert result['audience']['period']['comparisonAvailable'] is False
    short=analyze_commercial(request(collection=[{'startedAt':'2026-12-10T12:00:00Z'}]))
    assert any(c['count'] is None for c in short['trends']['detail_view']['heatmap'])


def test_geography_suppression_and_matrix_insufficient():
    p=request().products[0]|{'location_id':'city','region':'City'}
    result=analyze_commercial(request(products=[p],events=[event(i) for i in range(35)]))
    assert result['geography']['regions']==[]
    assert result['products'][0]['segment']=='Insufficient data'
    assert result['matrix']['thresholds']==[]


def test_invalid_period_and_metadata():
    with pytest.raises(ValueError): request(end=datetime(2026,11,1,tzinfo=timezone.utc))
    with pytest.raises(ValueError): analyze_commercial(request(collection=[]))


def test_discount_minor_units_reconcile_under_product_filter():
    products=[request().products[0]|{'id':f'p{i}'} for i in range(3)]
    lines=[sale(id=f'l{i}',product_id=f'p{i}',subtotal=1,order_subtotal=3,discount_total=1,order_total=2,amount_minor=200,quantity=1,returned_units=0) for i in range(3)]
    result=analyze_commercial(request(products=products,sales=lines))
    assert result['sales']['revenue']==2
    assert sum(round(p['revenue']*100) for p in result['products'])==200
    scoped=analyze_commercial(request(products=products,sales=lines,filters={'productId':'p0'}))
    assert scoped['sales']['revenue']==.67


def test_complete_fixture_matrix_and_geography():
    import importlib.util
    from pathlib import Path
    spec=importlib.util.spec_from_file_location('isolated_demo',Path(__file__).parents[1]/'demo/trove_commercial_demo.py')
    module=importlib.util.module_from_spec(spec);spec.loader.exec_module(module)
    result=module.build()
    assert {p['segment'] for p in result['products']}=={'Top performers','Hidden gems','Needs attention','Low engagement','Insufficient data'}
    assert result['geography']['regions'][0]['count']==6
    assert len(result['pareto'])==3
    assert sum(p['count'] for p in result['commercialTrends']['revenue'])==4700
    assert result['products'][0]['pricing']['status']=='available'
