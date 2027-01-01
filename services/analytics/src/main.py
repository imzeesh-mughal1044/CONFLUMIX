"""CONFLUMIX health and approved FORGE descriptive analytical calculations."""

from fastapi import FastAPI
from .telemetry import configure_library_logging
configure_library_logging()
from .access import AnalyticsAccess
from pydantic import BaseModel, Field
from .publisher import publisher_summary
from .discovery import DiscoverySummaryRequest, discovery_summary
from .forge_insights import insights, proposal_summary
from .forge_intelligence import ForgeIntelligenceRequest, analyze_forge_intelligence
from .forge_payments import payment_summary
from .haven import HavenDashboardRequest, dashboard as haven_dashboard
from .haven_needs import NeedSummaryRequest, NeedProgressRequest, need_progress, need_summary
from .haven_matching import MatchingRequest, matching_analysis
from .haven_resources import ResourceAnalysisRequest, resource_analysis
from .haven_claims import ClaimAnalysisRequest, claim_analysis
from .haven_forge import ForgeContributionRequest, forge_contributions
from .haven_impact import ImpactRequest, impact_analysis
from .haven_intelligence import HavenIntelligenceRequest, analyze_haven_intelligence
from .account import AccountAnalysisRequest, analyze_account

from .trove import BrowseRequest, ProductRequest, browse_analytics, product_analytics
from .seller_dashboard import SellerDashboardRequest, seller_dashboard_analytics
from .import_quality import ImportQualityRequest, import_quality
from .promotion_analytics import PromotionAnalysisRequest, promotion_analytics
from .order_analysis import OrderAnalysisRequest, analyze_orders
from .return_analysis import ReturnAnalysisRequest, analyze_returns
from .seller_insights import SellerInsightsRequest, analyze_seller_insights
from .trove_commercial import CommercialRequest, analyze_commercial
from .reuse_seller import ReuseSellerRequest, analyze_reuse_seller
from .reuse_browse import ReuseBrowseRequest, analyze_reuse_browse
from .reuse_benchmark import BenchmarkRequest, analyze_reuse_benchmark
from .reuse_resale import ResaleRequest, analyze_resale

app = FastAPI(
    title="CONFLUMIX Analytics",
    version="0.1.0",
    description="Approved FORGE descriptive calculations on API-scoped records.",
)
from .result_cache import AnalyticalResultCache

# Last-added middleware executes first: shared-key/body/admission protections
# must precede cache lookup even for a previously computed private response.
app.add_middleware(AnalyticalResultCache)
app.add_middleware(AnalyticsAccess)
from .telemetry import AnalyticsTelemetry
app.add_middleware(AnalyticsTelemetry)


@app.post("/v1/haven/resource-social-intelligence")
def haven_resource_social_intelligence(payload: HavenIntelligenceRequest) -> dict:
    return analyze_haven_intelligence(payload)

from .marketplace_intelligence import IntelligenceRequest, analyze_intelligence


@app.post("/v1/shared/engagement-analysis")
def shared_engagement_analysis(payload: IntelligenceRequest) -> dict:
    return analyze_intelligence(payload)

@app.post("/v1/haven/impact-analysis")
def analyze_haven_impact(payload: ImpactRequest) -> dict:
    return impact_analysis(payload)

@app.post("/v1/haven/resource-analysis")
def analyze_haven_resources(payload: ResourceAnalysisRequest) -> dict:
    return resource_analysis(payload)


@app.post("/v1/haven/claim-analysis")
def analyze_haven_claims(payload: ClaimAnalysisRequest) -> dict:
    return claim_analysis(payload)

@app.post("/v1/account/analysis")
def account_analysis(payload: AccountAnalysisRequest) -> dict:
    return analyze_account(payload)

@app.post("/v1/haven/organization-dashboard")
def summarize_haven_organization(payload: HavenDashboardRequest) -> dict:
    result = haven_dashboard(payload)
    result["needSummary"] = need_summary(payload.needs)
    return result

@app.post("/v1/haven/need-summary")
def summarize_owned_need_scope(payload: NeedSummaryRequest) -> dict:
    return need_summary(payload.needs)


@app.post("/v1/haven/need-progress")
def summarize_haven_need(payload: NeedProgressRequest) -> dict:
    return need_progress(payload)

class ForgePaymentsRequest(BaseModel):
    assignments: list[dict] = Field(default_factory=list, max_length=10000)


@app.post("/forge/payment-summary")
def summarize_forge_payments(payload: ForgePaymentsRequest) -> dict:
    return payment_summary(payload.assignments)


@app.post("/v1/reuse/price-benchmark")
def reuse_price_benchmark(payload: BenchmarkRequest) -> dict:
    return analyze_reuse_benchmark(payload)


@app.post("/v1/reuse/resale-intelligence")
def reuse_resale_intelligence(payload: ResaleRequest) -> dict:
    return analyze_resale(payload)


@app.post("/v1/reuse/browse-analysis")
def reuse_browse_analysis(payload: ReuseBrowseRequest) -> dict:
    return analyze_reuse_browse(payload)


@app.post("/v1/reuse/seller-dashboard-analysis")
def analyze_reuse_seller_dashboard(payload: ReuseSellerRequest) -> dict:
    return analyze_reuse_seller(payload)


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


@app.post("/v1/trove/order-analysis")
def analyze_trove_orders(payload: OrderAnalysisRequest) -> dict:
    return analyze_orders(payload)


@app.post("/v1/trove/return-analysis")
def analyze_trove_returns(payload: ReturnAnalysisRequest) -> dict:
    return analyze_returns(payload)


@app.post("/v1/trove/seller-insights")
def analyze_trove_seller_insights(payload: SellerInsightsRequest) -> dict:
    return analyze_seller_insights(payload)


@app.post("/v1/trove/commercial-intelligence")
def analyze_trove_commercial(payload: CommercialRequest) -> dict:
    return analyze_commercial(payload)


@app.post("/v1/haven/matching-analysis")
def analyze_haven_matching(payload: MatchingRequest) -> dict:
    return matching_analysis(payload)


from .public_mode_insights import PublicInsightsRequest, public_insights

@app.post("/v1/public/mode-insights")
def summarize_public_mode(payload: PublicInsightsRequest) -> dict:
    return public_insights(payload)
@app.post("/v1/haven/forge-analysis")
def analyze_forge_contributions(payload: ForgeContributionRequest) -> dict:
    return forge_contributions(payload)


@app.post("/v1/forge/skill-opportunity-intelligence")
def forge_skill_opportunity_intelligence(payload: ForgeIntelligenceRequest) -> dict:
    return analyze_forge_intelligence(payload)
