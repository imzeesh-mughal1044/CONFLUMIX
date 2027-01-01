"""Academic EDA on explicitly isolated fixtures; never connects to marketplace services."""
from pathlib import Path
import sys
import numpy as np
import pandas as pd
sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'services' / 'analytics'))
from src.charts import histogram
from src.academic_charts import boxes, save_panels


def main():
    output=Path("tmp/haven-intelligence-eda");output.mkdir(parents=True,exist_ok=True)
    frame=pd.DataFrame({"category":["Books"]*6+["Laptops"]*6,"unit":["items"]*12,
        "requested":[10,20,15,12,8,30,1,2,3,2,5,4],"received":[2,20,0,6,4,10,0,1,3,0,2,4],
        "unresolvedAgeDays":[2,5,7,10,14,20,1,8,12,16,21,30]})
    frame["outstanding"]=frame.requested-frame.received
    frame.to_csv(output/"ISOLATED_fixture_observations.csv",index=False)
    save_panels(output/"ISOLATED_age_distribution.png", "ISOLATED ACADEMIC FIXTURES — not marketplace activity", [
        histogram(frame.unresolvedAgeDays, 6, "Current unresolved age distribution", "Current unresolved age (days)", "Fixture records"),
        boxes({name: group.unresolvedAgeDays for name, group in frame.groupby("category", sort=False)},
              "Unresolved age by fixture category", "Fixture category", "Current unresolved age (days)")])
    summary=frame.groupby(["category","unit"])[["requested","received","outstanding"]].sum()
    summary.to_csv(output/"ISOLATED_compatible_quantity_summary.csv")
    stats={"mean":float(np.mean(frame.unresolvedAgeDays)),"median":float(np.median(frame.unresolvedAgeDays)),
        "populationSD":float(np.std(frame.unresolvedAgeDays,ddof=0)),"quartiles":np.percentile(frame.unresolvedAgeDays,[25,50,75]).tolist()}
    print("Isolated HAVEN EDA complete: 12 fixtures, compatible category/unit grouping, 1 figure, 2 CSV files.")
    print(stats)


if __name__=="__main__":
    main()
