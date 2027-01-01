"""Optional academic EDA verification. Isolated fixtures only; never loads marketplace data."""
import json
from pathlib import Path
import sys
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import numpy as np
import pandas as pd
from src.charts import histogram
from src.academic_charts import boxes, save_panels, save_heatmap

destination=Path('tmp/forge-intelligence-eda');destination.mkdir(parents=True,exist_ok=True)
frame=pd.DataFrame({'advertised_fixed_pkr':[1000+100*i for i in range(20)]+[100000]})
q=np.percentile(frame.advertised_fixed_pkr,[5,25,50,75,95],method='linear')
save_panels(destination/'isolated-budget-distribution.png', 'ISOLATED FORGE STATISTICAL FIXTURE — NOT LIVE MARKETPLACE DATA', [
    histogram(frame.advertised_fixed_pkr, 10, 'Advertised fixed budget distribution', 'Advertised fixed budget (PKR)', 'Observations'),
    boxes({'Advertised fixed budget': frame.advertised_fixed_pkr}, 'Budget quartiles and unusual values', 'Advertised fixed budget (PKR)', '', horizontal=True)])
declared=pd.DataFrame([[1,1,0],[1,1,1],[0,1,1]],columns=['Isolated Skill A','Isolated Skill B','Isolated Skill C'])
cooccurrence=declared.T.dot(declared)
save_heatmap(destination/'isolated-skill-cooccurrence.png', cooccurrence,
    'ISOLATED FIXTURE: skill co-occurrence\nDiagonal = distinct tasks requesting the skill')
(destination/'isolated-verification.json').write_text(json.dumps({'fixtureOnly':True,'budgetsRetained':len(frame),'percentiles':q.tolist(),'populationSD':float(np.std(frame.advertised_fixed_pkr)),'cooccurrence':cooccurrence.values.tolist()},indent=2))
print('Isolated Pandas/NumPy/Pygal/resvg EDA verified; no production reads or writes')
