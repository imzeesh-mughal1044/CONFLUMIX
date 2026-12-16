"""Read-only analytical identity; original display strings and records stay intact."""


def normalized_skill(value: str) -> str:
    # Match Publisher/API normalization, keeping punctuation (C# != C++).
    return " ".join(value.split()).lower()


def skill_key(value: str) -> str:
    if value.startswith("ref:"):
        return value  # Distinct reference UUIDs must never merge by label.
    if value.startswith("custom:"):
        return "custom:" + normalized_skill(value[len("custom:"):])
    return normalized_skill(value)


def skill_declarations(record: dict) -> dict[str, str]:
    """One occurrence per task/key; first original spelling supplies the label."""
    declared = record.get("skillDeclarations")
    if not isinstance(declared, list):
        skills = record.get("skills")
        declared = [{"key": value, "label": value} for value in skills if isinstance(value, str)] if isinstance(skills, list) else []
    result = {}
    for item in declared:
        if not isinstance(item, dict):
            continue
        key, label = item.get("key"), item.get("label")
        if not isinstance(key, str) or not isinstance(label, str) or not normalized_skill(label):
            continue
        key = skill_key(key)
        if key and key != "custom:":
            result.setdefault(key, label)
    return result
