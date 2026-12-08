export type SellerDashboardAnalytics = {
  status: "available" | "no_data" | "unavailable";
  filters: { from?: string | null; to?: string | null; category?: string | null };
  kpis: {
    totalCompletedOrderValue: number | null;
    averageOrderValue: number | null;
    medianOrderValue: number | null;
    orderCompletionRate: number | null;
    orderCancellationRate: number | null;
    returnRate: number | null;
    outOfStockPercentage: number | null;
    bestSellingCategories: string[];
    weeklyOrderActivity: Array<{ week: string; orderCount: number }>;
  };
  statistics: {
    minimumCompletedOrderValue: number | null;
    maximumCompletedOrderValue: number | null;
    completedOrderValueRange: number | null;
    meanOrderQuantity: number | null;
    medianOrderQuantity: number | null;
    completedOrderValuePopulationStdDev: number | null;
    categoryOrderFrequency: Array<{ category: string; orderCount: number }>;
    availabilityComparison: Array<{
      category: string;
      activeProducts: number;
      outOfStockProducts: number;
      completedOrderQuantity: number;
    }>;
  };
  orderStatusCounts: Record<string, number>;
  charts: {
    weeklyOrderValue: string | null;
    orderStatus: string | null;
    categorySales: string | null;
    orderValueHistogram: string | null;
  };
  dataQuality: {
    sourceRecords: Record<string, number>;
    duplicatesRemoved: Record<string, number>;
    invalidAmounts: number;
    invalidQuantities: number;
    invalidDates: number;
    invalidReferences: number;
    invalidStatuses: number;
    eligibleOrders: number;
    completedOrders: number;
    completedOrdersWithValidAmounts: number;
  };
  definitions: {
    completedOutcomeStatuses: string[];
    standardDeviation: string;
    valueMeaning: string;
  };
};
