export interface RealtimeEnvelope<T = unknown> {
  event: string;
  payload: T;
  timestamp?: string;
}

export function parseRealtimeEnvelope(raw: string): RealtimeEnvelope {
  try {
    const parsed = JSON.parse(raw) as Partial<RealtimeEnvelope>;
    return {
      event: parsed.event || "message",
      payload: parsed.payload,
      timestamp: parsed.timestamp,
    };
  } catch {
    return {
      event: "message",
      payload: raw,
      timestamp: new Date().toISOString(),
    };
  }
}

export function toAbsoluteWsUrl(wsUrl: string, locationOrigin?: string, locationProtocol?: string): string {
  const url = wsUrl.trim();
  if (!url) {
    return "";
  }
  if (url.startsWith("ws://") || url.startsWith("wss://")) {
    return url;
  }
  if (url.startsWith("/")) {
    const origin = locationOrigin || window.location.host;
    const protocol = locationProtocol || window.location.protocol;
    const wsProtocol = protocol === "https:" ? "wss" : "ws";
    return `${wsProtocol}://${origin}${url}`;
  }
  return url;
}

export function appendWsTicket(wsUrl: string, ticket: string): string {
  const normalized = wsUrl.trim();
  if (!normalized) {
    return "";
  }
  const separator = normalized.includes("?") ? "&" : "?";
  return `${normalized}${separator}ticket=${encodeURIComponent(ticket)}`;
}
