from src.haven_claims import ClaimAnalysisRequest, claim_analysis
from fastapi.testclient import TestClient
from src.main import app


def test_claim_analysis_http_contract_and_input_bound():
    client=TestClient(app)
    response=client.post('/v1/haven/claim-analysis',json={'claims':[],'contributions':[]})
    assert response.status_code==200
    assert response.json()['state']=='zero_observations'
    assert response.json()['approvalRate'] is None
    assert client.post('/v1/haven/claim-analysis',json={'claims':[{}]*10001}).status_code==422

def test_empty_is_not_unavailable():
    result=claim_analysis(ClaimAnalysisRequest())
    assert result['state']=='zero_observations'
    assert result['approvalRate'] is None and result['processing']['meanHours'] is None
    assert result['statuses']==[] and result['quantityGroups']==[]

def test_decided_denominator_partial_and_cancelled_review_history():
    rows=[{'id':'a','status':'approved','requestedQuantity':10,'approvedQuantity':4},
          {'id':'b','status':'rejected'},{'id':'c','status':'pending'},
          {'id':'d','status':'cancelled','reviewOutcome':'approved','requestedQuantity':5,'approvedQuantity':5}]
    result=claim_analysis(ClaimAnalysisRequest(claims=rows))
    assert result['decidedCount']==3 and result['approvedCount']==2
    assert result['pendingCount']==1 and result['partialApprovalCount']==1
    assert abs(result['approvalRate']-200/3)<1e-9
    assert result['partialApprovalRate']==50

def test_quantities_do_not_mix_units_or_categories_and_deduplicate():
    rows=[{'id':'a','status':'pending','category':'Books','unit':'items','requestedQuantity':2},
          {'id':'a','status':'pending','category':'Books','unit':'items','requestedQuantity':4},
          {'id':'b','status':'pending','category':'Books','unit':'items','requestedQuantity':8},
          {'id':'c','status':'pending','category':'Food','unit':'kg','requestedQuantity':100},
          {'id':'d','status':'pending','category':'Food','unit':'kg','requestedQuantity':'Infinity'}]
    result=claim_analysis(ClaimAnalysisRequest(claims=rows))
    assert result['claimCount']==4 and result['quality']['duplicateClaims']==1
    books=next(g for g in result['quantityGroups'] if g['category']=='Books')
    assert books['mean']==6 and books['median']==6 and sum(b['count'] for b in books['histogram'])==2
    assert len(result['quantityGroups'])==2 and result['quality']['invalidQuantityGroups']==1

def test_decision_durations_exclude_missing_invalid_and_negative():
    rows=[{'id':str(i),'status':'approved','createdAt':'2026-12-18T10:00:00Z','decidedAt':date} for i,date in enumerate(['2026-12-18T12:00:00Z',None,'bad','2026-12-18T09:00:00Z'])]
    result=claim_analysis(ClaimAnalysisRequest(claims=rows))
    assert result['processing']=={'sampleCount':1,'meanHours':2,'medianHours':2}
    assert result['quality']['invalidDecisionDurations']==3

def test_sandbox_funding_separate_mechanisms_no_duplicate_confirmation():
    rows=[{'id':'x','mechanism':'direct_money','amountMinor':10001,'paymentState':'sandbox_confirmed'},
          {'id':'x','mechanism':'direct_money','amountMinor':10001,'paymentState':'sandbox_confirmed'},
          {'id':'y','mechanism':'sponsored_purchase','amountMinor':20000,'paymentState':'sandbox_confirmed'},
          {'id':'z','mechanism':'direct_money','amountMinor':99999,'paymentState':'pending_sandbox'}]
    result=claim_analysis(ClaimAnalysisRequest(contributions=rows))
    amounts={g['mechanism']:g['total'] for g in result['confirmedAmountGroups']}
    assert amounts=={'direct_money':100.01,'sponsored_purchase':200}
    assert result['quality']['duplicateContributions']==1
    assert result['claimCount']==0

def test_percent_distribution_is_explicitly_insufficient_below_four():
    result=claim_analysis(ClaimAnalysisRequest(contributions=[{'id':str(i),'mechanism':'forge_publisher','percentage':i+1} for i in range(4)]))
    assert result['percentageGroups'][0]['fiveNumberSummary']==[1,1.75,2.5,3.25,4]
    one=claim_analysis(ClaimAnalysisRequest(contributions=[{'id':'x','mechanism':'forge_solver','percentage':2}]))
    assert one['percentageGroups'][0]['state']=='insufficient_data'


def test_trends_count_distinct_requests_without_inferred_payment_or_dates():
    result=claim_analysis(ClaimAnalysisRequest(contributions=[
        {'id':'a','mechanism':'physical_donation','createdAt':'2026-12-18T10:00:00Z'},
        {'id':'a','mechanism':'physical_donation','createdAt':'2026-12-18T10:00:00Z'},
        {'id':'b','mechanism':'direct_money','createdAt':'2026-12-19T10:00:00Z','paymentState':'intent'},
        {'id':'c','mechanism':'sponsored_purchase','createdAt':'invalid'},
    ]))
    assert result['monthlyTrends']==[{'month':'2026-12','mechanism':'direct_money','count':1},{'month':'2026-12','mechanism':'physical_donation','count':1}]
    assert result['confirmedAmountGroups']==[]
    assert result['quality']['invalidContributionDates']==1


def test_physical_trends_separate_units_and_never_infer_receipt():
    rows = [
        {'id':'a','category':'c','unit':'items','requestedQuantity':5,'approvedQuantity':3,'allocatedQuantity':3,'receivedQuantity':None,'createdAt':'2026-12-19T00:00:00Z'},
        {'id':'b','category':'c','unit':'kg','requestedQuantity':2,'allocatedQuantity':0,'createdAt':'2026-12-19T00:00:00Z'},
        {'id':'a','category':'c','unit':'items','requestedQuantity':5,'approvedQuantity':3,'allocatedQuantity':3,'receivedQuantity':None,'createdAt':'2026-12-19T00:00:00Z'},
    ]
    result = claim_analysis(ClaimAnalysisRequest(claims=rows))
    assert result['allocationGroups'] == [
        {'category':'c','unit':'items','offered':5.0,'approved':3.0,'allocated':3.0,'received':None},
        {'category':'c','unit':'kg','offered':2.0,'approved':0.0,'allocated':0.0,'received':None},
    ]
    assert result['physicalQuantityTrends'][0] == {'month':'2026-12','category':'c','unit':'items','offered':5.0}
def test_relay_conversion_counts_distinct_current_opportunities_and_not_receipts():
    from src.haven_claims import ClaimAnalysisRequest, claim_analysis
    result = claim_analysis(ClaimAnalysisRequest(
        matchingFresh=True, opportunities=[{"id": "a"}, {"id": "b"}],
        claims=[{"id": "1", "summary": {"opportunityId": "a", "condition": "good"}, "createdAt": "2026-12-19T12:00:00Z", "categoryName": "Laptops"},
                {"id": "2", "summary": {"opportunityId": "a", "condition": "good"}, "status": "cancelled", "createdAt": "2026-12-20T12:00:00Z", "categoryName": "Laptops"}]))
    assert result["matchingConversion"]["percentage"] == 50
    assert result["conditionCounts"] == [{"label": "good", "value": 2}]
    assert result["categoryCounts"] == [{"label": "Laptops", "value": 2}]
    assert result["weeklyPhysicalOffers"] == [{"label": "2026-12-14", "value": 2}]
    assert result["allocationGroups"] == []


def test_relay_stale_matching_is_unavailable_not_zero():
    from src.haven_claims import ClaimAnalysisRequest, claim_analysis
    result = claim_analysis(ClaimAnalysisRequest(matchingFresh=False, opportunities=[{"id": "a"}]))
    assert result["matchingConversion"]["state"] == "unavailable"
    assert result["matchingConversion"]["eligibleOpportunities"] is None
    assert result["matchingConversion"]["percentage"] is None

