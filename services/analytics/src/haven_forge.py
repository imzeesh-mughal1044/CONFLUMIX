"""Role-scoped FORGE support; compensation references are never solver income."""
import math
from collections import Counter
import numpy as np
import pandas as pd
from pydantic import BaseModel, Field
from typing import Literal

class ForgeContributionRequest(BaseModel):
    role: Literal['publisher', 'solver']
    activity: list[dict] = Field(default_factory=list, max_length=1000)
    contributions: list[dict] = Field(default_factory=list, max_length=1000)

def forge_contributions(payload: ForgeContributionRequest):
    scope = 'forge_' + payload.role
    rows = list({str(r['id']): r for r in payload.contributions if r.get('id') and
                 (r.get('mechanism') == scope or r.get('mechanism') == 'direct_money' and
                  (r.get('consent_snapshot') or {}).get('workspace') == scope)}.values())
    activity = {str(a['id']) for a in payload.activity if a.get('id')}
    confirmed = [r for r in rows if r.get('state') == 'sandbox_confirmed']
    amounts = [r['amount_minor'] for r in confirmed if isinstance(r.get('amount_minor'), int) and 0 < r['amount_minor'] <= 99999999999]
    percentages = [float(r['percentage']) for r in confirmed if r.get('mechanism') == scope and
                   isinstance(r.get('percentage'), (int, float)) and math.isfinite(r['percentage']) and 1 <= r['percentage'] <= 5]
    linked = {str(r.get('source_id')) for r in confirmed if r.get('mechanism') == scope} & activity
    weeks = Counter()
    invalid_dates = 0
    for r in confirmed:
        date = pd.to_datetime(r.get('confirmed_at'), utc=True, errors='coerce')
        if pd.isna(date):
            invalid_dates += 1
        else:
            weeks[(date - pd.Timedelta(days=date.weekday())).strftime('%Y-%m-%d')] += r.get('amount_minor', 0) if isinstance(r.get('amount_minor'), int) and 0 < r['amount_minor'] <= 99999999999 else 0
    def counts(key):
        return [{'label': k, 'value': v} for k, v in sorted(Counter(str(r.get(key) or 'unknown') for r in rows).items())]
    return {'state': 'available' if rows else 'empty', 'role': payload.role,
            'confirmedCount': len(confirmed), 'confirmedMinor': sum(amounts),
            'supportedNeeds': len({r.get('need_id') for r in confirmed if r.get('need_id')}),
            'meanPercentage': float(np.mean(percentages)) if percentages else None,
            'percentageSamples': len(percentages), 'paymentStates': counts('state'),
            'mechanisms': counts('mechanism'),
            'roles': [{'label': payload.role, 'value': len(confirmed)}],
            'weeklyConfirmed': [{'label': w, 'value': value / 100} for w, value in sorted(weeks.items())],
            'conversion': {'eligibleAssignments': len(activity), 'withConfirmedContribution': len(linked),
                           'percentage': len(linked) / len(activity) * 100 if activity else None},
            'quality': {'invalidConfirmedDates': invalid_dates, 'invalidConfirmedAmounts': len(confirmed) - len(amounts)},
            'definition': 'Sandbox-confirmed independent contributions only. No payout, received income, physical fulfillment or impact inferred. Conversion: distinct currently eligible completed assignments with a confirmed role-percentage contribution / current eligible assignments. Direct money is excluded from this denominator. UTC weeks start Monday.'}
