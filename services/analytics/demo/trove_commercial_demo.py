"""Explicitly isolated reproducible fixtures; no DB/network/ingestion access.

Writes a labelled component-test response under ignored .tmp only. Demonstrates
Pandas cross-tabs, NumPy quantiles and Decimal allocation through production
functions, plus a Matplotlib/Seaborn export for academic inspection.
"""
from datetime import datetime, timezone
from pathlib import Path
import json
import sys
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from src.trove_commercial import CommercialRequest, analyze_commercial


def build():
    products=[];events=[];saves=[];sales=[]
    for i,(views,saved,price) in enumerate([(30,1,100),(40,6,110),(60,2,120),(80,12,130),(0,0,140),(0,0,150)]):
        pid=f'isolated-product-{i}'
        products.append(dict(id=pid,title=f'Isolated fixture {i+1}',category='Fixture category',category_id='fixture-category',currency='PKR',price=price,stock=20,status='published',created_at='2026-10-01T00:00:00Z',published_at='2026-10-01T00:00:00Z',specs={'brand':'Fixture','model':'Demo','unit':'piece','package_quantity':1},location_id='fixture-city',region='Isolated City'))
        events.extend(dict(id=f'v-{i}-{j}',product_id=pid,type='detail_view',occurredAt=f'2026-12-{2+j%8:02d}T10:00:00Z',visitor=f'isolated-visitor-{j}',source='search' if j%2 else 'direct') for j in range(views))
        events.extend(dict(id=f'i-{i}-{j}',product_id=pid,type='impression',occurredAt='2026-12-02T10:00:00Z',visitor=f'isolated-visitor-{j}',source='category') for j in range(40))
        saves.extend(dict(id=f's-{i}-{j}',product_id=pid,saved_at='2026-12-03T10:00:00Z') for j in range(saved))
        if i<3:
            value=[3600,1000,100][i]
            sales.append(dict(id=f'l-{i}',product_id=pid,order_id=f'o-{i}',quantity=4,subtotal=value,order_subtotal=value,discount_total=0,status='completed',placed_at='2026-12-02T10:00:00Z',completed_at='2026-12-03T10:00:00Z',payment_state='offline_recorded',payment_record_state='offline_recorded',currency='PKR',payment_currency='PKR',order_total=value,amount_minor=value*100,refund_minor=0,returned_units=0))
    peers=[products[0]|{'id':f'isolated-peer-{i}','price':price} for i,price in enumerate([80,90,100,110,120])]
    return analyze_commercial(CommercialRequest(start=datetime(2026,12,1,19,tzinfo=timezone.utc),end=datetime(2026,12,11,19,tzinfo=timezone.utc),observedThrough=datetime(2026,12,12,tzinfo=timezone.utc),collection=[{'startedAt':'2026-10-01T00:00:00Z'}],products=products,events=events,saves=saves,sales=sales,comparables=peers))


if __name__=='__main__':
    result=build();out=Path('.tmp/trove-intelligence');out.mkdir(parents=True,exist_ok=True)
    (out/'isolated-fixture.json').write_text(json.dumps(result),encoding='utf8')
    import matplotlib
    matplotlib.use('Agg')
    import matplotlib.pyplot as plt
    import pandas as pd
    import seaborn as sns
    frame=pd.DataFrame(result['categories'])
    fig,ax=plt.subplots(figsize=(8,4));sns.barplot(data=frame,x='label',y='count',ax=ax,color='#0B5D63')
    ax.set(title='ISOLATED FIXTURE · observed category views',xlabel='Category',ylabel='Detail views');fig.tight_layout();fig.savefig(out/'isolated-academic-demo.png');plt.close(fig)
    print('Isolated fixture generated; no network or database writes.')
