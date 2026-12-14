import type { WorkroomContext } from "./task-execution-api";

export function workroomPermissions(context: Pick<WorkroomContext, "role" | "room" | "assignmentStatus">) {
  const participant = context.role === "owner" || context.role === "solver";
  const active = participant && context.assignmentStatus === "active";
  const working = ["solver-selected", "in-progress", "revision"].includes(context.room.status);
  const canCollaborate = active && (working || context.room.status === "submitted");
  return {
    canStartWork: active && context.role === "solver" && context.room.status === "solver-selected",
    canPostProgress: canCollaborate,
    canManageFiles: canCollaborate,
    canSubmitWork: active && context.role === "solver" && working,
    canRequestRevision: active && context.role === "owner" && context.room.status === "submitted",
    canAcceptSubmission: active && context.role === "owner" && context.room.status === "submitted",
    canCancel: active && context.role === "owner" && working,
    readOnly: !canCollaborate,
  };
}
