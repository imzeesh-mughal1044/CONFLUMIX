"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";

export const taskDashboardLinks = [
  ["Account overview", "/dashboard"],
  ["Publisher Studio", "/dashboard/tasks/publisher"],
  ["Solver Studio", "/dashboard/tasks/solver"],
  ["My Posted Tasks", "/dashboard/tasks/posted"],
  ["My Proposals", "/dashboard/tasks/proposals"],
] as const;

export const taskDashboardIsActive = (pathname: string, href: string) =>
  pathname === href || (href !== "/dashboard" && pathname.startsWith(`${href}/`));

export function TaskDashboardNav() {
  const pathname = usePathname();
  return (
    <nav className="task-dashboard-nav" aria-label="Personal dashboard">
      {taskDashboardLinks.map(([label, href]) => (
        <Link
          key={href}
          href={href}
          className={taskDashboardIsActive(pathname, href) ? "is-active" : ""}
          aria-current={taskDashboardIsActive(pathname, href) ? "page" : undefined}
        >
          {label}
        </Link>
      ))}
    </nav>
  );
}
