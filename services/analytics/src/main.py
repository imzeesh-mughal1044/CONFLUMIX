"""CONFLUMIX health and approved FORGE descriptive analytical calculations."""

from fastapi import FastAPI
from pydantic import BaseModel, Field
from .publisher import publisher_summary
from .discovery import DiscoverySummaryRequest, discovery_summary
from .forge_insights import insights, proposal_summary

from .trove import BrowseRequest, ProductRequest, browse_analytics, product_analytics
from .seller_dashboard import SellerDashboardRequest, seller_dashboard_analytics

from .trove import BrowseRequest, ProductRequest, browse_analytics, product_analytics
from .seller_dashboard import SellerDashboardRequest, seller_dashboard_analytics
from .import_quality import ImportQualityRequest, import_quality
from .promotion_analytics import PromotionAnalysisRequest, promotion_analytics

app = FastAPI(
    title="CONFLUMIX Analytics",
    version="0.1.0",
    description="Approved FORGE descriptive calculations on API-scoped records.",
)


class PublisherSummaryRequest(BaseModel):
    """Publisher-owned task records selected by the ASP.NET Core API."""

    tasks: list[dict] = Field(default_factory=list)


class ForgeInsightsRequest(BaseModel):
    tasks: list[dict] = Field(default_factory=list, max_length=10000)
    availability: list[dict] | None = None


class ForgeProposalsRequest(BaseModel):
    proposals: list[dict] = Field(default_factory=list, max_length=10000)
    includeComparison: bool = False


@app.get("/")
def root() -> dict[str, str]:
    return {
        "service": "Conflumix.Analytics",
        "status": "ok",
        "message": "TROVE Group 1 descriptive analytics endpoints are available.",
    }


@app.get("/health")
def health() -> dict[str, str]:
    return {"status": "ok"}


@app.post("/forge/publisher-summary")
def summarize_publisher(payload: PublisherSummaryRequest) -> dict:
    return publisher_summary(payload.tasks)


@app.post("/forge/discovery-summary")
def summarize_discovery(payload: DiscoverySummaryRequest) -> dict:
    return discovery_summary([task.model_dump() for task in payload.tasks])


@app.post("/forge/insights")
def analyze_forge(payload: ForgeInsightsRequest) -> dict:
    return insights(payload.tasks, payload.availability)


@app.post("/forge/proposal-summary")
def analyze_proposals(payload: ForgeProposalsRequest) -> dict:
    return proposal_summary(payload.proposals, include_comparison=payload.includeComparison)


@app.post("/v1/trove/browse-analysis")
def analyze_trove_browse(payload: BrowseRequest) -> dict:
    return browse_analytics(payload)


@app.post("/v1/trove/product-analysis")
def analyze_trove_product(payload: ProductRequest) -> dict:
    return product_analytics(payload)


@app.post("/v1/trove/seller-dashboard-analysis")
def analyze_trove_seller_dashboard(payload: SellerDashboardRequest) -> dict:
    return seller_dashboard_analytics(payload)


@app.post("/v1/trove/import-quality")
def analyze_trove_import(payload: ImportQualityRequest) -> dict:
    return import_quality(payload)


@app.post("/v1/trove/promotion-analysis")
def analyze_trove_promotions(payload: PromotionAnalysisRequest) -> dict:
    return promotion_analytics(payload)
