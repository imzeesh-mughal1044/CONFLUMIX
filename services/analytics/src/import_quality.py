"""Descriptive quality analysis for a seller-supplied import dataset.

This endpoint only analyses supplied rows. It does not authorize or import products.
"""

from typing import Any

import pandas as pd
from pydantic import BaseModel, Field


class ImportQualityRequest(BaseModel):
    rows: list[dict[str, Any]] = Field(max_length=500)
    identifier_column: str | None = None
    validation_statuses: list[str] = Field(default_factory=list)
    numeric_columns: list[str] = Field(default_factory=list, max_length=20)


def import_quality(payload: ImportQualityRequest) -> dict[str, Any]:
    frame = pd.DataFrame(payload.rows)
    frame = frame.map(lambda value: value.strip() if isinstance(value, str) else value)
    frame = frame.replace(r"^\s*$", pd.NA, regex=True)
    row_count, column_count = frame.shape
    missing = frame.isna()
    identifier = payload.identifier_column
    if identifier and identifier in frame.columns:
        values = frame[identifier].astype("string").str.casefold()
        duplicate_mask = values.notna() & values.duplicated(keep="first")
    else:
        duplicate_mask = pd.Series(False, index=frame.index)

    statuses = payload.validation_statuses
    valid = sum(status in ("ready", "valid") for status in statuses) if len(statuses) == row_count else 0
    invalid = row_count - valid if len(statuses) == row_count else 0
    columns = [str(name) for name in frame.columns]
    type_errors = []
    analytical_imputation = []
    for name in payload.numeric_columns:
        if name not in frame.columns:
            continue
        numeric = pd.to_numeric(frame[name], errors="coerce")
        invalid_values = int((frame[name].notna() & numeric.isna()).sum())
        type_errors.append({"column": name, "count": invalid_values})
        observed = numeric.dropna()
        if not observed.empty:
            median = float(observed.median())
            analytical_imputation.append({
                "column": name,
                "method": "median",
                "proposedValue": round(median, 2),
                "missingBefore": int(numeric.isna().sum()),
                "missingAfterAnalyticalOnly": 0,
                "observedCount": int(observed.count()),
            })
    return {
        "rows": row_count,
        "columns": column_count,
        "missingByColumn": [
            {
                "column": name,
                "count": int(missing[name].sum()),
                "percentage": round(float(missing[name].mean() * 100), 1) if row_count else 0,
            }
            for name in columns
        ],
        "duplicateCount": int(duplicate_mask.sum()),
        "validCount": valid,
        "invalidCount": invalid,
        "validPercentage": round(valid / row_count * 100, 1) if row_count else 0,
        "invalidPercentage": round(invalid / row_count * 100, 1) if row_count else 0,
        "missingMatrix": missing.astype(int).values.tolist(),
        "columnNames": columns,
        "typeErrors": type_errors,
        "analyticalImputation": analytical_imputation,
        "note": "Missing values and duplicates are observations only; no operational values were imputed.",
    }
