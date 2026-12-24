import type { Metadata } from "next";
import "./globals.css";
import "./public.css";
import "./forge.css";
import {EngagementObserver} from "@/components/system/engagement-observer";
import {FeedbackProvider} from "@/components/system/feedback-provider";
import {GeographicUrlObserver} from "@/components/system/geographic-url-observer";

export const metadata: Metadata = {
  title: { default: "CONFLUMIX", template: "%s | CONFLUMIX" },
  description: "The multi-mode marketplace for local exchange.",
  icons: { icon: "/brand/conflumix-favicon.png" },
};

export default function RootLayout({ children }: Readonly<{ children: React.ReactNode }>) {
  return (
    <html lang="en">
      <body><FeedbackProvider><GeographicUrlObserver/><EngagementObserver/>{children}</FeedbackProvider></body>
    </html>
  );
}
