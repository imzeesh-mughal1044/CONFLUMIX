"use client";

import { useEffect } from "react";
import { discoverySource, detailSource, rememberListingClick, enableEngagement, engagementPolicy, flushEngagement, qualifyEvent,
  stopEngagement, type EngagementEntity, type EngagementSource } from "@/services/engagement-tracking";

// Invisible markers are mounted only by successful public detail renderers.
export function DetailEngagement({ entityType, entityId }: { entityType: EngagementEntity; entityId: string }) {
  useEffect(() => {
    if (entityType !== "reuse_listing") return;
    let sent = false, live = true;
    const visible = () => {
      if (!live || sent || document.hidden) return;
      sent = true;
      // Existing daily authenticated RELAY series remains available while the new
      // migration is pending. The API disables this legacy writer at activation.
      void import("@/services/reuse-commerce-api").then(api => api.recordReuseListingView(entityId)).catch(() => {});
    };
    queueMicrotask(visible);
    document.addEventListener("visibilitychange", visible);
    return () => { live = false; document.removeEventListener("visibilitychange", visible); };
  }, [entityType, entityId]);
  return <span hidden data-intelligence-detail={entityType} data-intelligence-id={entityId} />;
}

export function EngagementObserver() {
  useEffect(() => {
    const abort = new AbortController();
    let cleanup = () => {};
    void enableEngagement(abort.signal).then(active => {
      if (!active || abort.signal.aborted || !("IntersectionObserver" in window)) return;
      type Card = { node: HTMLElement; ratio: number; timer?: ReturnType<typeof setTimeout>;
        impressionId: string | null; source: EngagementSource; entity: EngagementEntity; id: string; href: string };
      const cards = new Map<HTMLElement, Card>();
      const details = new WeakSet<HTMLElement>();
      const source = (node: HTMLElement) => node.dataset.intelligenceSource as EngagementSource || discoverySource(new URL(location.href));
      const check = (card: Card) => {
        if (card.timer) clearTimeout(card.timer);
        card.timer = undefined;
        if (card.ratio < engagementPolicy.visibleRatio || document.visibilityState !== "visible" || !card.node.isConnected) return;
        card.timer = setTimeout(() => {
          card.timer = undefined;
          if (card.ratio < engagementPolicy.visibleRatio || document.hidden || !card.node.isConnected) return;
          const event = qualifyEvent(card.entity, card.id, "impression", card.source);
          if (event) card.impressionId = event.id;
        }, engagementPolicy.visibleMs);
      };
      const observer = new IntersectionObserver(entries => {
        for (const entry of entries) {
          const card = cards.get(entry.target as HTMLElement);
          if (!card) continue;
          card.ratio = entry.isIntersecting ? entry.intersectionRatio : 0;
          check(card);
        }
      }, { threshold: [0, engagementPolicy.visibleRatio, 1] });
      const scan = () => {
        for (const [node, card] of cards) if (!node.isConnected || node.dataset.intelligenceId !== card.id ||
          node.dataset.intelligenceHref !== card.href || source(node) !== card.source) {
          if (card.timer) clearTimeout(card.timer);
          observer.unobserve(node); cards.delete(node);
        }
        document.querySelectorAll<HTMLElement>("[data-intelligence-entity]").forEach(node => {
          if (cards.has(node)) return;
          const card: Card = { node, ratio: 0, impressionId: null, source: source(node),
            entity: node.dataset.intelligenceEntity as EngagementEntity, id: node.dataset.intelligenceId!, href: node.dataset.intelligenceHref! };
          cards.set(node, card); observer.observe(node);
        });
        if (!document.hidden) document.querySelectorAll<HTMLElement>("[data-intelligence-detail]").forEach(node => {
          if (details.has(node)) return;
          details.add(node);
          const entity = node.dataset.intelligenceDetail as EngagementEntity, id = node.dataset.intelligenceId!;
          qualifyEvent(entity, id, "detail_view", detailSource(entity, id));
        });
      };
      const changed = () => { cards.forEach(check); scan(); };
      const clicked = (event: MouseEvent) => {
        // Next Link prevents the native default while performing client navigation.
        // Observe its trusted activation after target handlers without dropping it.
        if (!event.isTrusted || event.button !== 0 || event.metaKey || event.ctrlKey || event.altKey || event.shiftKey || document.hidden) return;
        const link = (event.target as Element).closest<HTMLAnchorElement>("a[href]");
        const contact = link?.closest<HTMLElement>("[data-intelligence-contact]");
        if (contact && link && /^(tel:|mailto:|https:\/\/wa\.me\/)/.test(link.href)) {
          qualifyEvent("reuse_listing", contact.dataset.intelligenceContact!, "contact_initiation", "direct");
          return;
        }
        const node = link?.closest<HTMLElement>("[data-intelligence-entity]");
        const card = node && cards.get(node);
        if (!link || !card || new URL(link.href).origin !== location.origin || new URL(link.href).pathname !== card.href) return;
        const actualSource = source(card.node);
        qualifyEvent(card.entity, card.id, "listing_click", actualSource, actualSource === card.source ? card.impressionId : null);
        rememberListingClick(card.entity, card.id, actualSource);
      };
      const mutations = new MutationObserver(scan);
      mutations.observe(document.body, { childList: true, subtree: true, attributes: true,
        attributeFilter: ["data-intelligence-id", "data-intelligence-detail", "data-intelligence-entity"] });
      document.addEventListener("visibilitychange", changed);
      document.addEventListener("click", clicked);
      window.addEventListener("pagehide", flushEngagement);
      scan();
      cleanup = () => {
        cards.forEach(card => { if (card.timer) clearTimeout(card.timer); });
        observer.disconnect(); mutations.disconnect();
        document.removeEventListener("visibilitychange", changed); document.removeEventListener("click", clicked);
        window.removeEventListener("pagehide", flushEngagement);
      };
    });
    return () => { abort.abort(); cleanup(); stopEngagement(); };
  }, []);
  return null;
}
