import { handlePilot } from "@/lib/bff/pilot-server";

export const runtime = "nodejs";
export const dynamic = "force-dynamic";
export const GET = handlePilot;
export const HEAD = handlePilot;
export const POST = handlePilot;
export const PUT = handlePilot;
export const PATCH = handlePilot;
export const DELETE = handlePilot;
export const OPTIONS = handlePilot;
