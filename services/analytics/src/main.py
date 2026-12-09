"""CONFLUMIX health and approved FORGE descriptive analytical calculations."""

from fastapi import FastAPI
from pydantic import BaseModel, Field
from .publisher import publisher_summary
from .discovery import discovery_summary

app = FastAPI(
    title="CONFLUMIX Analytics",
    version="0.1.0",
    description="Approved FORGE descriptive calculations on API-scoped records.",
)


@app.get("/")
def root() -> dict[str, str]:
    return {
        "service": "Conflumix.Analytics",
        "status": "ok",
        "message": "FORGE publisher and discovery descriptive calculations are available.",
    }


@app.get("/health")
def health() -> dict[str, str]:
    return {"status": "ok"}


class PublisherInput(BaseModel):
    tasks: list[dict] = Field(max_length=10000)


@app.post("/forge/publisher-summary")
def forge_publisher_summary(payload: PublisherInput) -> dict:
    return publisher_summary(payload.tasks)


@app.post("/forge/discovery-summary")
def forge_discovery_summary(payload: PublisherInput) -> dict:
    return discovery_summary(payload.tasks)
