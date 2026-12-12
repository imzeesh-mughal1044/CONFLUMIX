import { taskRequest } from "./task-api";

export type FeedbackTab = "received" | "submitted" | "pending";
export type TaskFeedbackItem = { id: string; taskId: string; taskTitle: string; rating?: number|null; comment?: string | null; status?: string; createdAt?: string; authorName?: string };
export type TaskFeedbackPage = { items: TaskFeedbackItem[]; counts: Record<FeedbackTab, number> & { awaitingPublication: number }; page: number; pageSize: number; total: number };
export const getTaskFeedback = (tab: FeedbackTab, page: number, signal?: AbortSignal) => taskRequest<TaskFeedbackPage>(`/api/tasks/feedback?tab=${tab}&page=${page}`, { signal });
