"""Stable geographic grouping for authorized observations, with legacy compatibility.

No name matching creates a geographic relationship. Source IDs determine identity;
context and short IDs only disambiguate chart labels. Rows lacking IDs retain their
legacy label cohort and are never merged into an identified place by name.
"""
import pandas as pd


def regional_distribution(rows: list[dict], *, location_kind: str, minimum: int = 5) -> dict:
    """API-resolved administrative IDs only. Never infer audience from listing location.

    Small cells are withheld without a residual total (avoids subtraction disclosure).
    Names are display-only; no reverse geocoding or new reference catalogue.
    """
    if location_kind not in {"listing", "task", "need", "organization", "audience"} or minimum < 5:
        raise ValueError("Explicit location meaning and minimum >= 5 required")
    groups, audience_subjects = {}, {}
    for row in rows:
        identifier, level = row.get("locationId"), row.get("level")
        if not identifier or level not in {"province", "district", "city"}:
            continue
        key = (str(identifier), level)
        if location_kind == "audience":
            # Audience privacy depends on distinct subjects, not repeated events
            # from one person/browser. Never return these internal pseudonyms.
            subject = row.get("subjectId")
            if not subject:
                continue
            seen = audience_subjects.setdefault(key, set())
            if str(subject) in seen:
                continue
            seen.add(str(subject))
        cell = groups.setdefault(key, {"locationId": str(identifier), "label": str(row.get("label") or "Unnamed region"), "level": level, "count": 0})
        cell["count"] += 1
    return {"locationKind": location_kind, "minimum": minimum,
            "status": "available" if any(g["count"] >= minimum for g in groups.values()) else "insufficient_data",
            "suppressionApplied": any(g["count"] < minimum for g in groups.values()),
            "regions": sorted([g for g in groups.values() if g["count"] >= minimum], key=lambda g: (-g["count"], g["locationId"]))}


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
