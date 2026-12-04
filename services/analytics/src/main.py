"""Minimal FastAPI scaffold for the CONFLUMIX analytics service.

This service currently exposes health/identity endpoints only. Descriptive
analytics, dataset extraction, and visualization remain planned work.
"""

from fastapi import FastAPI

app = FastAPI(
    title="CONFLUMIX Analytics",
    version="0.1.0",
    description="Portability scaffold for the planned descriptive analytics service.",
)


@app.get("/")
def root() -> dict[str, str]:
    return {
        "service": "Conflumix.Analytics",
        "status": "portability-scaffold",
        "message": "Descriptive analytics endpoints are not implemented yet.",
    }


@app.get("/health")
def health() -> dict[str, str]:
    return {"status": "ok"}
