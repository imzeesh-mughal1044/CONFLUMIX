from src.import_quality import ImportQualityRequest, import_quality


def test_missing_and_duplicate_identifier_are_descriptive() -> None:
    result = import_quality(ImportQualityRequest(
        rows=[{"sku": "A", "title": " First ", "price": ""},
              {"sku": "a", "title": "Second", "price": "12"}],
        identifier_column="sku",
        validation_statuses=["ready", "invalid"],
    ))
    assert result["rows"] == 2
    assert result["columns"] == 3
    assert result["duplicateCount"] == 1
    assert result["missingByColumn"][2]["count"] == 1
    assert result["validPercentage"] == 50
    assert result["missingMatrix"] == [[0, 0, 1], [0, 0, 0]]


def test_empty_dataset_has_no_division_error() -> None:
    result = import_quality(ImportQualityRequest(rows=[]))
    assert result["rows"] == 0
    assert result["missingByColumn"] == []
    assert result["validPercentage"] == 0


def test_numeric_errors_and_imputation_are_analytical_only() -> None:
    rows = [{"title": "A", "price": "10"}, {"title": "B", "price": "bad"},
            {"title": "C", "price": "20"}, {"title": "D", "price": ""}]
    result = import_quality(ImportQualityRequest(rows=rows, numeric_columns=["price"]))
    assert result["typeErrors"] == [{"column": "price", "count": 1}]
    assert result["analyticalImputation"][0]["proposedValue"] == 15
    assert result["analyticalImputation"][0]["missingBefore"] == 2
    assert rows[1]["price"] == "bad"  # No mutation of import data.
