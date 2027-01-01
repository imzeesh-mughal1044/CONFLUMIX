import type { Metadata } from "next";
import "./globals.css";
import "./public.css";
import "./forge.css";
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
  const theme = await readServerTheme();
  return (
    <html lang="en" data-theme={theme.preference === "dark" ? "dark" : "light"} suppressHydrationWarning>
      <head><script dangerouslySetInnerHTML={{__html: themeBootstrap(theme.preference)}}/></head>
      <body><ThemeProvider initialPreference={theme.preference} initialAccountId={theme.accountId}><FeedbackProvider><GeographicUrlObserver/>{children}</FeedbackProvider></ThemeProvider></body>
    </html>
  );
}
