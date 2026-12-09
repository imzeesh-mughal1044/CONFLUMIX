import { NextResponse } from "next/server";

// Temporary development diagnostics: allowlisted stages only, never identity/token data.
export async function POST(request: Request) {
  if (process.env.NODE_ENV !== "development") return new NextResponse(null, { status: 404 });
  const origin = request.headers.get("origin");
  if (origin !== new URL(request.url).origin) return new NextResponse(null, { status: 403 });
  const stage = new URL(request.url).searchParams.get("stage");
  if (!["password-start", "password-ok", "password-failed", "profile-start", "profile-ok", "profile-failed", "navigate"].includes(stage ?? "")) return new NextResponse(null, { status: 400 });
  console.info("[auth-diagnostic]", { stage, host: new URL(request.url).host, hasAuthCookie: /(?:^|;\s*)sb-[^=]+-auth-token(?:\.\d+)?=/.test(request.headers.get("cookie") ?? "") });
  return new NextResponse(null, { status: 204 });
}
