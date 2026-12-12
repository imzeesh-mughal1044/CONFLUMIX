import type { ProposalAnalytics } from "./task-analytics-api";

const object = (value: unknown): value is Record<string, unknown> => value !== null && typeof value === "object" && !Array.isArray(value);
const number = (value: unknown): value is number => typeof value === "number" && Number.isFinite(value);
const statistics = (value: unknown) => object(value) && Object.values(value).every(item => item === null || number(item));
const frequencies = (value: unknown) => Array.isArray(value) && value.every(item => object(item) && typeof item.label === "string" && number(item.value) && item.value >= 0);

export function readProposalAnalytics(value: unknown): ProposalAnalytics {
  const valid = object(value)
    && number(value.totalSubmitted) && Number.isInteger(value.totalSubmitted) && value.totalSubmitted >= 0
    && number(value.decidedCount) && Number.isInteger(value.decidedCount) && value.decidedCount >= 0 && value.decidedCount <= value.totalSubmitted
    && [value.acceptanceRate, value.rejectionRate, value.pendingPercentage].every(rate => rate === null || (number(rate) && rate >= 0 && rate <= 100))
    && (value.negotiation===undefined||(object(value.negotiation)&&frequencies(value.negotiation.pricingModes)&&frequencies(value.negotiation.confirmationOutcomes)&&number(value.negotiation.pendingConfirmations)&&statistics(value.negotiation.agreedDifference)&&typeof value.negotiation.definition==="string"))
    && (value.compensationComparison === undefined || (Array.isArray(value.compensationComparison) && value.compensationComparison.every(row => object(row)
      && typeof row.label === "string" && typeof row.proposalId === "string" && typeof row.status === "string" && typeof row.pricingMode === "string"
      && [row.currency,row.budgetType,row.confirmationStatus].every(item => item === null || typeof item === "string")
      && [row.offered,row.requested,row.minimum,row.preferred,row.maximum,row.negotiated,row.agreed].every(item => item === null || (number(item) && item > 0)))))
    && frequencies(value.statuses) && frequencies(value.activity)
    && Array.isArray(value.compensationGroups) && value.compensationGroups.every(group => {
      if (!object(group) || typeof group.label !== "string" || !statistics(group.statistics) || !object(group.box)) return false;
      const box = group.box;
      return typeof box.available === "boolean" && statistics(box.statistics)
        && (box.reason === undefined || typeof box.reason === "string")
        && Array.isArray(box.outliers) && box.outliers.every(number)
        && (!box.available || (number(box.lowerWhisker) && number(box.upperWhisker) && object(box.statistics)
          && [box.statistics.q1, box.statistics.median, box.statistics.q3, box.statistics.maximum].every(number)));
    });
  if (!valid) throw new Error("Proposal analytics returned an unsupported response. Retry analytics or contact the platform team if this continues.");
  return value as ProposalAnalytics;
}
