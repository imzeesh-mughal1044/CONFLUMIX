import type { ForgeProfile } from "./forge-profile-api";
import { forgeRoleComplete } from "./forge-profile-api";

export type ForgeNavigationState =
  | { status: "loading" | "error" }
  | { status: "ready"; publisher: boolean; solver: boolean };
export type ForgeNavigationLink = readonly [label: string, href: string];

export function forgeProfileNavigation(profile: ForgeProfile): ForgeNavigationState {
  return { status: "ready", publisher: forgeRoleComplete(profile, "publisher"), solver: forgeRoleComplete(profile, "solver") };
}

export function forgeLandingLinks(state: ForgeNavigationState): ForgeNavigationLink[] {
  if (state.status !== "ready") return [];
  const publisher: ForgeNavigationLink = state.publisher
    ? ["Publisher Studio", "/dashboard/tasks/publisher"] : ["Post a Task", "/tasks/new"];
  const solver: ForgeNavigationLink = state.solver
    ? ["Solver Studio", "/dashboard/tasks/solver"] : ["Browse Tasks", "/tasks/browse"];
  return [solver, publisher];
}

// Management navigation is deliberately separate from marketplace participation actions.
export function forgeStudioLinks(state: ForgeNavigationState): ForgeNavigationLink[] {
  if (state.status !== "ready") return [];
  const links: ForgeNavigationLink[] = [];
  if (state.publisher) links.push(["Publisher Studio", "/dashboard/tasks/publisher"]);
  if (state.solver) links.push(["Solver Studio", "/dashboard/tasks/solver"]);
  return links;
}

export function forgeNavigationIsActive(pathname: string, href: string) {
  const within = (prefix: string) => pathname === prefix || pathname.startsWith(`${prefix}/`);
  if (href === "/dashboard/tasks/publisher") return within(href) || within("/dashboard/tasks/posted");
  if (href === "/dashboard/tasks/solver") return within(href) || within("/dashboard/tasks/proposals");
  return within(href);
}
