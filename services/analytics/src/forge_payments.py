"""Participant-scoped descriptive contract and Sandbox values; never solver payouts."""
import pandas as pd
import numpy as np


def payment_summary(records):
    df = pd.DataFrame(records, columns=["id", "status", "currency", "agreedAmount", "paymentState", "amountMinor"]).drop_duplicates("id")
    df = df[df.currency.eq("PKR")].copy()
    agreed = pd.to_numeric(df.agreedAmount, errors="coerce").replace([np.inf, -np.inf], np.nan)
    amount = pd.to_numeric(df.amountMinor, errors="coerce").replace([np.inf, -np.inf], np.nan)
    verified = df.status.eq("completed") & df.paymentState.eq("sandbox_confirmed") & amount.gt(0) & agreed.gt(0) & (amount - agreed * 100).abs().lt(.01)
    states = df.paymentState.fillna("not_started")
    return {"assignmentCount": len(df), "completedAgreedValue": float(agreed[df.status.eq("completed") & agreed.gt(0)].sum()),
            "verifiedSandboxCount": int(verified.sum()), "verifiedSandboxValue": float(amount[verified].sum() / 100),
            "paymentStates": [{"label": str(k).replace("_", " "), "value": int(v)} for k, v in states.value_counts().items()],
            "currency": "PKR", "limitation": "Verified Sandbox test payments are not solver earnings or payouts."}
