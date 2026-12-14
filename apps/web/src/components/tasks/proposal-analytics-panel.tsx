"use client";

import { useEffect, useState } from "react";
import { getProposalAnalytics, type ProposalAnalytics } from "@/services/task-analytics-api";
import { ProposalAnalyticsContent } from "./proposal-analytics-content";

export function ProposalAnalyticsPanel({ taskId, refreshKey, enabled = true }: { taskId?: string; refreshKey?: unknown; enabled?: boolean }) {
  const [data, setData] = useState<ProposalAnalytics | null>(null);
  const [error, setError] = useState("");
  const [loading, setLoading] = useState(true);
  const [retry, setRetry] = useState(0);
  useEffect(() => {
    if (!enabled) return;
    let active = true;
    let controller: AbortController | undefined;
    const refresh = () => {
      controller?.abort();
      const request = new AbortController(); controller = request;
      setLoading(true); setError(""); setData(null);
      void getProposalAnalytics(taskId, request.signal).then(value => {
        if (active && !request.signal.aborted) setData(value);
      }).catch(cause => {
        if (active && !request.signal.aborted) setError(cause instanceof Error ? cause.message : "Proposal analytics unavailable.");
      }).finally(() => { if (active && !request.signal.aborted) setLoading(false); });
    };
    refresh();
    window.addEventListener("focus", refresh);
    return () => { active = false; controller?.abort(); window.removeEventListener("focus", refresh); };
  }, [taskId, refreshKey, retry, enabled]);
  return <ProposalAnalyticsContent data={data} loading={loading || !enabled} error={error} taskId={taskId} onRetry={() => setRetry(value => value + 1)}/>;
}
