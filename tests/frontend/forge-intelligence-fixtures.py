"""Clearly isolated computed responses for populated UI tests. No network or database."""
import json
from pathlib import Path
import sys
from uuid import uuid5,NAMESPACE_URL
sys.path.insert(0,str(Path('services/analytics').resolve()))
from src.forge_intelligence import ForgeIntelligenceRequest,analyze_forge_intelligence

root=Path('.tmp/forge-intelligence');root.mkdir(parents=True,exist_ok=True)
tasks=[];events=[]
for i in range(20):
    tid=str(uuid5(NAMESPACE_URL,f'ISOLATED-FORGE-{i}'))
    proposals=[{'id':f'isolated-proposal-{i}-{j}','status':'pending','at':'2026-12-20T00:00:00Z','applicant':f'isolated-applicant-{j}','amount':1000+i*100} for j in range(i+1)]
    tasks.append({'id':tid,'title':f'ISOLATED TEST Task {i+1:02d}','status':'published','categoryId':str(uuid5(NAMESPACE_URL,'isolated-forge-category')),'category':'Isolated analytical test category','budget':1000+i*100,'budgetType':'fixed','currency':'PKR','arrangement':'remote','duration':'One day','experience':'beginner','scope':{'isolated':True},'publishedAt':'2026-12-05T00:00:00Z','deadline':'2027-01-05T00:00:00Z','isPublic':True,'isOwner':False,'skills':[{'key':'ref:isolated-a','label':'Isolated Skill A'},{'key':'ref:isolated-b','label':'Isolated Skill B'}],'proposals':proposals,'assignedAt':None,'completedAt':None,'firstSubmission':None})
    for j in range(30+i):
        events.append({'id':f'isolated-view-{i}-{j}','task_id':tid,'type':'detail_view','occurredAt':'2026-12-25T05:00:00Z','visitor':f'isolated-browser-{j}','source':'direct','impressionId':None})
for role in ['publisher','solver']:
    body=analyze_forge_intelligence(ForgeIntelligenceRequest(role=role,start='2026-12-01T19:00:00Z',end='2026-12-31T19:00:00Z',observedThrough='2026-12-25T10:00:00Z',collection=[{'startedAt':'2026-11-01T00:00:00Z'}],tasks=tasks,events=events if role=='publisher' else [],ownSkills=[{'key':'ref:isolated-a','label':'Isolated Skill A'}]))
    (root/f'fixture-{role}.json').write_bytes(json.dumps(body,indent=2,allow_nan=False).encode('utf-8'))
print('Two labeled isolated UI response fixtures computed; no submissions')
