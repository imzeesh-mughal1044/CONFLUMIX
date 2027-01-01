import type { Metadata } from "next";
import { headers } from "next/headers";
import "./globals.css";
import "./public.css";
import "./forge.css";
import "@/components/system/workspace-navigation.css";
import {EngagementObserver} from "@/components/system/engagement-observer";
import {FeedbackProvider} from "@/components/system/feedback-provider";
import {GeographicUrlObserver} from "@/components/system/geographic-url-observer";
import {ThemeProvider} from "@/components/system/theme-provider";
import {readServerTheme} from "@/lib/server-theme";
import {themeBootstrap} from "@/lib/theme";
import "./appearance.css";

export const metadata: Metadata = {
  title: { default: "CONFLUMIX", template: "%s | CONFLUMIX" },
  description: "The multi-mode marketplace for local exchange.",
  icons: { icon: "/brand/conflumix-favicon.png" },
};

export default async function RootLayout({ children }: Readonly<{ children: React.ReactNode }>) {
  // A request-specific CSP nonce requires request-time rendering. Static assets
  // and optimized public images retain their independent bounded HTTP caching.
  if (process.env.NODE_ENV === "production") await headers();
  return (
    <html lang="en">
      <body><FeedbackProvider><GeographicUrlObserver/><EngagementObserver/>{children}</FeedbackProvider></body>
    </html>
  );
}
