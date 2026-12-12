"""Descriptive asking-price summary for an API-filtered RELAY result set."""

import numpy as np
import pandas as pd
from pydantic import BaseModel, Field


class BrowseItem(BaseModel):
    id: str
    askingPrice: float | None = None
    currency: str = "PKR"


class ReuseBrowseRequest(BaseModel):
    items: list[BrowseItem] = Field(default_factory=list)


def analyze_reuse_browse(payload: ReuseBrowseRequest) -> dict:
    if not payload.items:
        return {"status": "no_data", "count": 0, "validPriceCount": 0,
                "meanAskingPrice": None, "medianAskingPrice": None, "currency": "PKR"}
    frame = pd.DataFrame([item.model_dump() for item in payload.items])
    frame = frame.drop_duplicates(subset=["id"])
    prices = pd.to_numeric(frame.loc[frame["currency"] == "PKR", "askingPrice"], errors="coerce")
    prices = prices[np.isfinite(prices) & (prices >= 0)]
    return {"status": "available" if len(prices) else "insufficient_data",
            "count": int(len(frame)), "validPriceCount": int(len(prices)),
            "meanAskingPrice": round(float(np.mean(prices)), 2) if len(prices) else None,
            "medianAskingPrice": round(float(np.median(prices)), 2) if len(prices) else None,
            "currency": "PKR"}
