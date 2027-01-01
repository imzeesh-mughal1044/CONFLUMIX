"""Isolated renderer fixture. Never calls a marketplace endpoint or writes business data."""
import json
import sys
from pathlib import Path
from uuid import UUID
sys.path[:0]=['services/analytics','services/analytics/tests']
from test_haven_intelligence import payload,entity,event,match
from src.haven_intelligence import HavenIntelligenceRequest,analyze_haven_intelligence

entities=[entity(i,id=str(UUID(int=i)),requested=20,received=i%4,allocated=5,title=f'ISOLATED RENDERER need {i}',publishedAt=f'2026-12-{i:02}T00:00:00Z',priority='urgent' if i%3==0 else 'standard') for i in range(1,13)]
events=[event(i,entityId=str(UUID(int=i))) for i in range(1,13)]
matches=[match(i,entityId=str(UUID(int=i)),pool=f'pool-{i}') for i in range(1,13)]
source=payload(entities=entities,events=events,matches=matches)
result=analyze_haven_intelligence(HavenIntelligenceRequest(**source))
destination=Path('.tmp/haven-intelligence/ISOLATED-renderer-response.json');destination.parent.mkdir(parents=True,exist_ok=True)
destination.write_text(json.dumps(result),encoding='utf-8')
destination.with_name('ISOLATED-renderer-drill.json').write_text(json.dumps(analyze_haven_intelligence(HavenIntelligenceRequest(**(source|{'filters':{'entityId':str(UUID(int=1))}})))),encoding='utf-8')
print('Isolated renderer response generated. No network or database access.')
