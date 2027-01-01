# Final Data Science implementation traceability

26 December 2026. Source evidence for the lead's separate32-page academic document (maximum50pages), not a replacement paper or final screenshot collection. Verification and readiness are separate in [final verification](../testing/FINAL_MARKETPLACE_INTELLIGENCE_VERIFICATION.md). Existing baseline history is retained; source presence alone does not certify acceptance.

## Pipeline and responsibility

User-authored marketplace records and consented shared observations → validated PostgreSQL records → authenticated ASP.NET scoped snapshots → protected FastAPI/Pandas/NumPy descriptive computation → React/Recharts presentation. CSV acquisition has its own browser parsing and server preview/confirmed draft-loading path. Python has no unrestricted DB credential and makes no marketplace writes. Matplotlib/Seaborn are isolated academic EDA, not interactive website chart engines.

| Concept | Actual source/function | Data, API and practical use | Verification / limits |
|---|---|---|---|
| CSV acquisition | `apps/web/src/services/spreadsheet.ts::parseSpreadsheetCsv`; `import-export.ts::parseProductFile` | Browser File text, BOM removal, quoted commas/newlines/escaped quotes, unclosed-quote rejection; ExcelJS only for XLSX | Parser is TypeScript, not Pandas.5MB/500row bounds and unique/nonempty headers; no production listing is needed for preview |
| Header normalization / mapping | `import-export.ts::automaticMapping`, `validateImport` | Existing aliases/normalized names, one destination/column, required product-name mapping | Invalid or duplicate rows remain explicit; no automatic publication |
| Numeric / category / attribute transformation | `services/trove-transfer.ts::prepareTransferImport`, `attribute-contract.ts::importedAttributeValue` | Enabled current taxonomy/category IDs, standard/custom attribute references, typed values/units, decimal/boolean/multiple-choice handling | Missing values stay null unless an explicit approved imputation choice is confirmed; absent definitions are not invented |
| Server validation / structured loading | `apps/api/TroveTransferEndpoints.cs::PreviewImport`, `CheckRows`, `ExecuteImport` | `/api/seller/trove/transfers/imports/preview` and `/execute`; seller/store from bearer, parameterized SKU checks, immutable operation scope, private draft inserts and attribute snapshots | Preview performs validation; execute is separate confirmed write. Existing operation ID provides replay behavior. No new permanent listing is created for this phase |
| Missing values / import quality | `services/analytics/src/import_quality.py::import_quality` (19 onward), `TroveAnalyticsEndpoints.ImportQualityAsync` | API `/api/seller/trove/import-quality` → protected `/v1/trove/import-quality`; Pandas DataFrame/map/replace/isna/to_numeric, duplicates/type errors, median analytical proposal | Quality analysis neither authorizes import nor silently fills operational values. Current website distinguishes proposed imputation and explicit saved-draft choice |
| Finite validation / duplicate handling | `intelligence_statistics.py::finite`, `describe`; `trove_commercial.py::unique`; HAVEN adapter `minor`/`analyze_haven_intelligence` | Authorized snapshots; numerical validation, distinct IDs and kind/ID grains | Null/invalid/nonfinite observations are not zero. Current snapshot and historical event grains stay separate |
| Mean/median/mode/variance/SD/quartiles/percentiles/IQR | `intelligence_statistics.py::describe` | NumPy mean/median/percentile/var/std, Counter modes with ties; shared ranges/histograms across all four modes | Population ddof0; linear quantiles; unusual values require8samples and are flagged, retained |
| Frequency / cross-tabulation | `intelligence_statistics.py::frequencies`/`crosstab`; `forge_intelligence.py::analyze_forge_intelligence`; `haven_intelligence.py::analyze_haven_intelligence` | Skill/category and HAVEN category/recorded-priority cross-tabs; Pandas crosstab, Counter/dictionary frequencies | Record frequency is not mixed physical quantity, labor shortage or verified social urgency |
| Time series / rolling / geographic standardization | `intelligence_statistics.py::temporal`; `reuse_resale.py::series`; `geography.py::regional_distribution` | Existing UTC records transformed to Asia/Karachi; qualified visibility/activity trends, complete seven-day rolling windows; canonical IDs | Missing coverage/partial windows remain null. Geography requires explicit meaning and5-observation minimum; no dataset reimport |
| Ratios and comparable populations | Shared `ratio`/`period_change`; `trove_commercial.py::signature`/`benchmark`; `forge_intelligence.py::comparable_key`; RELAY benchmark module | Linked CTR; distinct commercial cohorts by genuine category/specs/condition/unit/currency/basis/location | No independent action/view ratio called attributed conversion; incomparable cohorts unavailable |
| Correlation / deterministic segmentation | Shared `correlation`; TROVE/RELAY/FORGE matrices; HAVEN age-vs-period-view adapter | NumPy varied-pair Pearson; documented minimum cohorts and category medians; transparent fulfillment and recorded-priority groups | No causation, prediction, learned ranking or charity score. HAVEN requires20comparable observations and otherwise reports insufficient data |
| Exact money and compatible units | `haven_intelligence.py::minor`; existing C# decimal/long payment and percentage policies | PKR integer minor totals, separate sponsorship order values; current requested/allocated/received groups by category/unit | Financial confirmation is not receipt/disbursement. No books/kg/laptops/currencies summed as one value |
| Browser visualization | `components/intelligence/intelligence-charts.tsx` plus mode adapters | Recharts TrendChart, CategoryChart, Histogram, ComparativeRange, matrix, heatmap, flow; accessible observation tables | Website JavaScript/React, not Python plotting. Loading/zero/missing/insufficient/unavailable remain distinct |
| Academic EDA | `services/analytics/scripts/demo_shared_intelligence.py`, `demo_relay_resale.py`, `demo_forge_intelligence.py`; root `scripts/demo_haven_intelligence.py::main` | Pandas DataFrames/CSV, NumPy statistics, Matplotlib figure/savefig, Seaborn histplot/boxplot/heatmap as used per script | Explicit isolated fixtures, ignored output directories, never loaded as real analytics. No final academic screen capture set |

## Marketplace source boundaries

| Mode / page group | Actual adapter and route | Evidence and important distinction |
|---|---|---|
| Shared NPM/RUS/TSM/DON visibility foundation | `MarketplaceIntelligenceEndpoints`, `marketplace_intelligence.analyze_intelligence`, `/api/intelligence/entities/{type}/{id}` | [Shared methods](SHARED_MARKETPLACE_INTELLIGENCE.md); prospective persisted observations, owner exclusion, no inferred visitors/history |
| TROVE NPM-08/09/12/14/15, DS-02 and public NPM-02/03 dependencies | `TroveCommercialIntelligenceEndpoints`, `trove_commercial.analyze_commercial`, `/api/seller/trove/intelligence`; `/dashboard/new-products/analytics` | [TROVE methods](TROVE_COMMERCIAL_INTELLIGENCE.md); completed/settled merchandise is distinct from stock/cart/order intention; CSV route preserved |
| RELAY RUS-02/09/10/12 and DS-03; approved Community extension | `ReuseResaleIntelligenceEndpoints`, `reuse_resale.analyze_resale`; Professional `/dashboard/reuse/analytics`, Community `/account/reuse/listings/analytics` | [RELAY methods](RELAY_RESALE_INTELLIGENCE.md); asking/completed evidence separate, Community has no inappropriate commercial revenue funnel |
| FORGE TSM-02/03/07/08/09 and DS-04 | `ForgeIntelligenceEndpoints`, `forge_intelligence.analyze_forge_intelligence`; Publisher/Solver Studio analytical children | [FORGE methods](FORGE_SKILL_AND_OPPORTUNITY_INTELLIGENCE.md); public opportunities vs private participant records; no worker ranking or automatic selection |
| HAVEN DON-03/06/07/09/11/12 and DS-05 | `HavenIntelligenceEndpoints`, `haven_intelligence.analyze_haven_intelligence`; Organization Studio analytics and existing contributor analytics tab | [HAVEN methods](HAVEN_RESOURCE_AND_SOCIAL_IMPACT_INTELLIGENCE.md); consent/compatibility/submission/allocation/receipt/Sandbox money remain distinct |

Page IDs above follow existing dated group evidence, not invented new Blueprint pages. The older Enhancement document does not supply a separate new Community/HAVEN intelligence page ID. Prompt03/05 provide those explicit extensions. Academic DSA/DB/SE/Networks/Security implementation references remain in each mode method document and the implementation checklists.

## Actual Python library inventory

| Library | Actual imports/functions and files | Classification |
|---|---|---|
| Pandas | DataFrame, to_numeric, to_datetime, crosstab, groupby/resample/rolling, missing/duplicate handling; shared statistics, import_quality, four mode adapters | Production descriptive computation; also tests/EDA |
| NumPy | isfinite, mean/median/percentile/var/std/histogram/corrcoef/outer where actually called in shared/FORGE/HAVEN source | Production numerical methods; also fixtures/EDA |
| FastAPI / Pydantic | FastAPI routes, bounded request models, Field/validators in `src/main.py` and adapters | HTTP service and validation, not statistical libraries |
| Matplotlib | pyplot.subplots/figure/savefig/close in isolated demo scripts | Academic EDA only; not website charts |
| Seaborn | histplot/boxplot in HAVEN demo; shared/RELAY/FORGE EDA calls as present | Academic EDA only |
| Decimal / collections / datetime | Exact integral money validation; Counter/defaultdict/sets; timezone-aware boundaries and actual durations | Standard library production helpers; no ML |
| pytest / httpx test client | `services/analytics/tests` | Verification only; existing Starlette/httpx deprecation is reported separately |

Representative excerpts and precise refreshed source-line references are maintained below by the verification pass. No installed-only library is counted as implemented statistical work.

## Eight representative actual source excerpts

Source line ranges were read from the final working tree on 26 December 2026. Excerpts are not independent acceptance evidence.

### 1. `apps/web/src/services/spreadsheet.ts` — lines 20–26

```typescript
  text = text.replace(/^\uFEFF/, "");
  for (let index = 0; index < text.length; index++) {
    const character = text[index];
    if (character === '"') {
      if (quoted && text[index + 1] === '"') { cell += '"'; index++; }
      else quoted = !quoted;
    } else if (!quoted && (character === "," || character === "\n" || character === "\r")) {
```

### 2. `apps/web/src/services/trove-transfer.ts` — lines 59–66

```typescript
    const attributes = Object.entries(mapping).flatMap(([header, field]) => {
      const raw = row.source[header]?.trim();
      if (!raw || (field !== "brand" && !field.startsWith("attribute:"))) return [];
      const definition = field === "brand" ? definitions.find(item => item.label.toLowerCase() === "brand") :
        definitions.find(item => item.id === field.slice("attribute:".length));
      if (!definition) return []; // This optional field does not apply to this row's category.
      const value: unknown = definition.validation?.typed?importedAttributeValue(definition,raw):definition.dataType === "number" ? Number.isFinite(Number(raw)) ? Number(raw) : raw :
        definition.dataType === "boolean" ? raw.toLowerCase() === "true" ? true : raw.toLowerCase() === "false" ? false : raw :
```

### 3. `apps/api/TroveTransferEndpoints.cs` — lines 206–210

```csharp
        var seenSkus = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var result = new List<CheckedRow>(source.Length);
        foreach (var row in source)
        {
            var issues = new List<string>();
```

### 4. `services/analytics/src/import_quality.py` — lines 20–26

```python
    frame = pd.DataFrame(payload.rows)
    frame = frame.map(lambda value: value.strip() if isinstance(value, str) else value)
    frame = frame.replace(r"^\s*$", pd.NA, regex=True)
    row_count, column_count = frame.shape
    missing = frame.isna()
    identifier = payload.identifier_column
    if identifier and identifier in frame.columns:
```

### 5. `services/analytics/src/intelligence_statistics.py` — lines 58–65

```python
        q1, median, q3 = np.percentile(array, [25, 50, 75], method="linear")
        counts = Counter(clean)
        maximum_frequency = max(counts.values())
        iqr = q3 - q1
        result = base | {"mean": finite(np.mean(array)), "median": finite(median),
            "modes": sorted(k for k, v in counts.items() if v == maximum_frequency),
            "modeFrequency": maximum_frequency, "minimum": min(clean), "maximum": max(clean),
            "variance": finite(np.var(array, ddof=0)), "standardDeviation": finite(np.std(array, ddof=0)),
```

### 6. `services/analytics/src/marketplace_intelligence.py` — lines 85–90

```python
    for row in current:
        impression = impressions.get(row["impressionId"])
        if row["type"] == "listing_click" and impression and impression["visitor"] == row["visitor"] and impression["source"] == row["source"] and 0 <= (row["occurredAt"] - impression["occurredAt"]).total_seconds() <= 1800:
            attributed.add(impression["id"])
    coverage = payload.collectionStartedAt <= previous_start and payload.observedThrough >= payload.end
    previous_impressions = {r["id"]:r for r in previous if r["type"]=="impression"}
```

### 7. `services/analytics/src/haven_intelligence.py` — lines 200–204

```python
    cross = pd.crosstab(frame.category.fillna("Unknown"),frame.priority.fillna("Unavailable"))
    insights = list(audience["insights"])
    if len(ages) >= 5:
        median = float(np.median(ages))
        older = sum(x > median for x in ages)
```

### 8. `scripts/demo_haven_intelligence.py` — lines 19–25

```python
    figure,axes=plt.subplots(1,2,figsize=(11,4.5))
    sns.histplot(data=frame,x="unresolvedAgeDays",bins=6,ax=axes[0],color="#0B5D63")
    sns.boxplot(data=frame,x="category",y="unresolvedAgeDays",ax=axes[1],color="#B0C7C7")
    figure.suptitle("ISOLATED ACADEMIC FIXTURES — not marketplace activity")
    axes[0].set(xlabel="Current unresolved age (days)",ylabel="Fixture records")
    axes[1].set(xlabel="Fixture category",ylabel="Current unresolved age (days)")
    figure.tight_layout();figure.savefig(output/"ISOLATED_age_distribution.png",dpi=150);plt.close(figure)
```
