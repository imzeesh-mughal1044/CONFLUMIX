export type AnalyticsStatus =
  | "available"
  | "insufficient_data"
  | "no_data"
  | "unavailable";
export type BrowseAnalytics = {
  histogramBins?: {from: number; to: number; count: number}[];
  categoryAvailabilityRows?: {label: string; value: number}[];
  status: AnalyticsStatus;
  totalObservations: number;
  validObservations: number;
  excludedObservations: number;
  statistics: null | {
    meanPrice: number;
    medianPrice: number;
    minimumPrice: number;
    maximumPrice: number;
    priceRange: number;
    quartiles: null | { q1: number; q2: number; q3: number };
    mostFrequentCategory: string | null;
    availabilityPercentage: number | null;
  };
  charts: null | {
    priceHistogram: string | null;
    categoryAvailability: string | null;
  };
};
export type ProductAnalytics = {
  status: AnalyticsStatus;
  totalObservations: number;
  validObservations: number;
  excludedObservations: number;
  meanRating: number | null;
  medianRating: number | null;
  ratingFrequency: Record<string, number>;
  ratingPercentages: Record<string, number>;
  listingCompletenessPercentage: number | null;
  mostFrequentReturnReason: string | null;
  ratingDistributionChart: string | null;
};
