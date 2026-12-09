export type AuthProfile = {
  accountId: string;
  authUserId: string;
  email: string;
  status: string;
  fullName: string;
  displayName: string;
  sellerAccess: {
    hasSellerProfile: boolean;
    hasActiveParticipation: boolean;
    hasStore: boolean;
    hasSubmittedDocuments?: boolean;
    hasSellerWorkspace: boolean;
    activationStatus?: "active" | "incomplete";
    identityStatus?: "not_submitted" | "profile_complete" | "pending_review" | "accepted" | "requires_changes" | "rejected" | null;
    primaryMode?: "trove" | "reuse" | null;
    canPublishProducts?: boolean;
  };
};

export type ProfileSyncErrorCode =
  | "config"
  | "unauthorized"
  | "unavailable"
  | "rejected"
  | "unknown";

export class ProfileSyncError extends Error {
  readonly code: ProfileSyncErrorCode;
  readonly status?: number;
  readonly transient: boolean;

  constructor(message: string, code: ProfileSyncErrorCode, status?: number) {
    super(message);
    this.name = "ProfileSyncError";
    this.code = code;
    this.status = status;
    this.transient =
      code === "unavailable" ||
      (code === "unknown" &&
        (status === 408 ||
          status === 425 ||
          status === 429 ||
          (typeof status === "number" && status >= 500)));
  }
}

const apiBaseUrl = process.env.NEXT_PUBLIC_API_BASE_URL?.replace(/\/+$/, "") ?? "";

function messageFromBody(body: unknown): string | null {
  if (!body || typeof body !== "object") return null;
  const record = body as Record<string, unknown>;
  const detail = typeof record.detail === "string" ? record.detail.trim() : "";
  const title = typeof record.title === "string" ? record.title.trim() : "";
  return detail || title || null;
}

function errorCodeFromBody(body: unknown): string | null {
  if (!body || typeof body !== "object") return null;
  const value = (body as Record<string, unknown>).errorCode;
  return typeof value === "string" ? value : null;
}

function isAuthProfile(body: unknown): body is AuthProfile {
  if (!body || typeof body !== "object") return false;
  const record = body as Record<string, unknown>;
  const hasStrings = ["accountId", "authUserId", "email", "status", "fullName", "displayName"].every(
    (key) => typeof record[key] === "string",
  );
  if (!hasStrings || !record.sellerAccess || typeof record.sellerAccess !== "object") return false;
  const sellerAccess = record.sellerAccess as Record<string, unknown>;
  return ["hasSellerProfile", "hasActiveParticipation", "hasStore", "hasSellerWorkspace"].every(
    (key) => typeof sellerAccess[key] === "boolean",
  );
}

export async function ensureAuthProfile(accessToken: string): Promise<AuthProfile> {
  if (!apiBaseUrl) {
    throw new ProfileSyncError(
      "Profile synchronization is not configured. Add NEXT_PUBLIC_API_BASE_URL to the web environment.",
      "config",
    );
  }

  let response: Response;
  try {
    response = await fetch(`${apiBaseUrl}/api/auth/me`, {
      headers: {
        Accept: "application/json",
        Authorization: `Bearer ${accessToken}`,
      },
      cache: "no-store",
    });
  } catch {
    throw new ProfileSyncError(
      "The CONFLUMIX profile service could not be reached. Check that the API is running and try again.",
      "unavailable",
    );
  }

  let body: unknown = null;
  try {
    body = await response.json();
  } catch {
    body = null;
  }

  if (response.ok) {
    if (!isAuthProfile(body)) {
      throw new ProfileSyncError(
        "The profile service returned an invalid response.",
        "unknown",
        response.status,
      );
    }
    return body;
  }

  const detail = messageFromBody(body);
  const serverCode = errorCodeFromBody(body);
  if (serverCode === "profile_service_not_configured" || serverCode === "database_not_configured") {
    throw new ProfileSyncError(
      detail || "The profile service database is not configured.",
      "config",
      response.status,
    );
  }
  if (response.status === 401 || response.status === 403) {
    throw new ProfileSyncError(
      detail || "Your sign-in session could not be verified by the profile service.",
      "unauthorized",
      response.status,
    );
  }
  if (response.status === 503 || response.status === 502 || response.status === 504) {
    throw new ProfileSyncError(
      detail || "The profile service is temporarily unavailable. Please try again.",
      "unavailable",
      response.status,
    );
  }
  if (response.status >= 500) {
    throw new ProfileSyncError(
      detail || "The profile service could not complete account synchronization. Please try again.",
      "unavailable",
      response.status,
    );
  }

  throw new ProfileSyncError(
    detail || "Profile synchronization failed. Please try again.",
    "rejected",
    response.status,
  );
}
