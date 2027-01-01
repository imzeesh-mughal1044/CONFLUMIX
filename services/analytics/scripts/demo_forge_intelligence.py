"""Optional academic EDA verification. Isolated fixtures only; never loads marketplace data."""
import json
from pathlib import Path
import matplotlib
matplotlib.use('Agg')
import matplotlib.pyplot as plt
import numpy as np
import pandas as pd
import seaborn as sns

destination=Path('tmp/forge-intelligence-eda');destination.mkdir(parents=True,exist_ok=True)
frame=pd.DataFrame({'advertised_fixed_pkr':[1000+100*i for i in range(20)]+[100000]})
q=np.percentile(frame.advertised_fixed_pkr,[5,25,50,75,95],method='linear')
fig,axes=plt.subplots(1,2,figsize=(10,4))
sns.histplot(data=frame,x='advertised_fixed_pkr',bins=10,ax=axes[0],color='#0B5D63')
sns.boxplot(data=frame,x='advertised_fixed_pkr',ax=axes[1],color='#83d2d4')
fig.suptitle('ISOLATED FORGE STATISTICAL FIXTURE — NOT LIVE MARKETPLACE DATA')
fig.tight_layout();fig.savefig(destination/'isolated-budget-distribution.png',dpi=120);plt.close(fig)
declared=pd.DataFrame([[1,1,0],[1,1,1],[0,1,1]],columns=['Isolated Skill A','Isolated Skill B','Isolated Skill C'])
cooccurrence=declared.T.dot(declared)
fig,axis=plt.subplots(figsize=(6,5));sns.heatmap(cooccurrence,annot=True,fmt='d',cmap='GnBu',ax=axis)
axis.set_title('ISOLATED FIXTURE: skill co-occurrence\nDiagonal = distinct tasks requesting the skill')
fig.tight_layout();fig.savefig(destination/'isolated-skill-cooccurrence.png',dpi=120);plt.close(fig)
(destination/'isolated-verification.json').write_text(json.dumps({'fixtureOnly':True,'budgetsRetained':len(frame),'percentiles':q.tolist(),'populationSD':float(np.std(frame.advertised_fixed_pkr)),'cooccurrence':cooccurrence.values.tolist()},indent=2))
print('Isolated Pandas/NumPy/Matplotlib/Seaborn EDA verified; no production reads or writes')
