import pytest
from src.haven_forge import ForgeContributionRequest, forge_contributions

def row(id='c', role='publisher', **extra):
    return {'id': id, 'mechanism': 'forge_'+role, 'state': 'sandbox_confirmed', 'source_id': 'a', 'need_id': 'n', 'amount_minor': 20000, 'percentage': 4, 'confirmed_at': '2026-12-19T12:00:00Z', **extra}

def test_forge_exact_confirmed_cohort_and_distinct_conversion():
    result = forge_contributions(ForgeContributionRequest(role='publisher',activity=[{'id':'a'},{'id':'b'}],contributions=[row(),row(),row('d',mechanism='direct_money',consent_snapshot={'workspace':'forge_publisher'},percentage=None,amount_minor=125),row('foreign',role='solver'),row('other',mechanism='trove_seller'),row('unpaid',state='intent')]))
    assert result['confirmedCount']==2
    assert result['confirmedMinor']==20125
    assert result['meanPercentage']==4
    assert result['supportedNeeds']==1
    assert result['conversion']=={'eligibleAssignments':2,'withConfirmedContribution':1,'percentage':50}
    assert result['weeklyConfirmed']==[{'label':'2026-12-14','value':201.25}]
    assert sum(r['value'] for r in result['paymentStates'])==3

def test_solver_never_includes_publisher_or_unrelated_direct_money():
    result=forge_contributions(ForgeContributionRequest(role='solver',contributions=[row(),row('s',role='solver',percentage=3),row('independent',mechanism='direct_money',consent_snapshot={'workspace':'donor'})]))
    assert result['confirmedCount']==1
    assert result['meanPercentage']==3
    assert result['conversion']['percentage'] is None
    assert result['roles']==[{'label':'solver','value':1}]

def test_empty_retains_chart_contract_and_null_denominators():
    result=forge_contributions(ForgeContributionRequest(role='publisher'))
    assert result['state']=='empty'
    assert result['confirmedMinor']==0
    assert result['meanPercentage'] is None
    assert result['paymentStates']==[]
    assert result['conversion']['percentage'] is None

def test_invalid_dates_amounts_and_percentages_do_not_fabricate_statistics():
    result=forge_contributions(ForgeContributionRequest(role='publisher',contributions=[row(amount_minor=-1,percentage=float('nan'),confirmed_at='invalid')]))
    assert result['confirmedMinor']==0
    assert result['meanPercentage'] is None
    assert result['weeklyConfirmed']==[]
    assert result['quality']=={'invalidConfirmedDates':1,'invalidConfirmedAmounts':1}

def test_role_vocabulary_is_closed():
    with pytest.raises(ValueError):ForgeContributionRequest(role='seller')
