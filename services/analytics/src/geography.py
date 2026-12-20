"""Stable geographic grouping for authorized observations, with legacy compatibility.

No name matching creates a geographic relationship. Source IDs determine identity;
context and short IDs only disambiguate chart labels. Rows lacking IDs retain their
legacy label cohort and are never merged into an identified place by name.
"""
import pandas as pd


def geographic_labels(frame: pd.DataFrame) -> pd.Series:
    def text(value):
        return str(value).strip() if value is not None and not pd.isna(value) else ""
    groups = []
    for _, row in frame.iterrows():
        label = text(row.get("locality")) or "Unknown"
        geo, legacy = text(row.get("locationId")), text(row.get("localityId"))
        identity = "geo:" + geo if geo else "legacy:" + legacy if legacy else "label:" + label.casefold()
        context = text(row.get("locationContext"))
        display = label + " · " + context if context and context != label else label
        groups.append((identity, display))
    first = {}
    for identity, label in groups:
        first.setdefault(identity, label)
    duplicates = pd.Series(list(first.values()), dtype="object").value_counts()
    labels = {key: (label + " · " + key.split(":", 1)[1][:8] if duplicates.get(label, 0) > 1 else label)
              for key, label in first.items()}
    return pd.Series([labels[key] for key, _ in groups], index=frame.index, dtype="object")
