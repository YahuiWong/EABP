import RealtimeAPI from "@/api/system/realtime.api";

export interface RealtimeMessageEnvelope<T = unknown> {
  event: string;
  payload: T;
  timestamp?: string;
}

interface UseRawWebSocketOptions {
  reconnectDelay?: number;
  autoReconnect?: boolean;
}

type RealtimeMessageHandler = (message: RealtimeMessageEnvelope) => void;

const DEFAULT_RECONNECT_DELAY = 5000;

export function useRawWebSocket(options: UseRawWebSocketOptions = {}) {
  const socket = ref<WebSocket | null>(null);
  const isConnected = ref(false);
  const messages = ref<RealtimeMessageEnvelope[]>([]);
  const endpoint = ref(import.meta.env.VITE_APP_WS_ENDPOINT || "");

  const reconnectDelay = options.reconnectDelay ?? DEFAULT_RECONNECT_DELAY;
  const autoReconnect = options.autoReconnect ?? true;

  const listeners = new Map<string, Set<RealtimeMessageHandler>>();
  let reconnectTimer: number | null = null;
  let heartbeatTimer: number | null = null;
  let manualClose = false;

  async function connect(endpointOverride?: string) {
    manualClose = false;
    clearReconnectTimer();

    const preConnect = await RealtimeAPI.preConnect();
    const wsBaseUrl = endpointOverride || endpoint.value || preConnect.wsUrl;
    endpoint.value = wsBaseUrl;
    const wsUrl = appendTicket(toAbsoluteWsUrl(wsBaseUrl || preConnect.wsUrl), preConnect.ticket);

    const ws = new WebSocket(wsUrl);
    socket.value = ws;

    ws.onopen = () => {
      isConnected.value = true;
      startHeartbeat();
      emit({
        event: "system",
        payload: "WebSocket connected",
        timestamp: new Date().toISOString(),
      });
    };

    ws.onmessage = (event: MessageEvent<string>) => {
      const parsed = parseEnvelope(event.data);
      messages.value.push(parsed);
      dispatch(parsed);
    };

    ws.onerror = () => {
      emit({
        event: "system",
        payload: "WebSocket error",
        timestamp: new Date().toISOString(),
      });
    };

    ws.onclose = () => {
      isConnected.value = false;
      stopHeartbeat();
      emit({
        event: "system",
        payload: "WebSocket disconnected",
        timestamp: new Date().toISOString(),
      });
      if (!manualClose && autoReconnect) {
        scheduleReconnect();
      }
    };
  }

  function disconnect() {
    manualClose = true;
    stopHeartbeat();
    clearReconnectTimer();
    if (socket.value) {
      socket.value.close();
      socket.value = null;
    }
    isConnected.value = false;
  }

  function sendRaw(payload: string) {
    if (socket.value?.readyState === WebSocket.OPEN) {
      socket.value.send(payload);
    }
  }

  function on(eventName: string, handler: RealtimeMessageHandler) {
    const handlers = listeners.get(eventName) ?? new Set<RealtimeMessageHandler>();
    handlers.add(handler);
    listeners.set(eventName, handlers);
  }

  function off(eventName: string, handler?: RealtimeMessageHandler) {
    const handlers = listeners.get(eventName);
    if (!handlers) {
      return;
    }
    if (!handler) {
      handlers.clear();
      listeners.delete(eventName);
      return;
    }
    handlers.delete(handler);
    if (handlers.size === 0) {
      listeners.delete(eventName);
    }
  }

  function scheduleReconnect() {
    clearReconnectTimer();
    reconnectTimer = window.setTimeout(() => {
      void connect(endpoint.value);
    }, reconnectDelay);
  }

  function clearReconnectTimer() {
    if (reconnectTimer !== null) {
      window.clearTimeout(reconnectTimer);
      reconnectTimer = null;
    }
  }

  function startHeartbeat() {
    stopHeartbeat();
    heartbeatTimer = window.setInterval(() => {
      if (socket.value?.readyState === WebSocket.OPEN) {
        socket.value.send("ping");
      }
    }, 20000);
  }

  function stopHeartbeat() {
    if (heartbeatTimer !== null) {
      window.clearInterval(heartbeatTimer);
      heartbeatTimer = null;
    }
  }

  function emit(message: RealtimeMessageEnvelope) {
    messages.value.push(message);
    dispatch(message);
  }

  function dispatch(message: RealtimeMessageEnvelope) {
    const handlers = listeners.get(message.event);
    if (!handlers) {
      return;
    }
    handlers.forEach((handler) => handler(message));
  }

  function parseEnvelope(raw: string): RealtimeMessageEnvelope {
    try {
      const parsed = JSON.parse(raw) as Partial<RealtimeMessageEnvelope>;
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

  function appendTicket(wsUrl: string, ticket: string) {
    const url = wsUrl.trim();
    if (!url) {
      throw new Error("WebSocket endpoint is empty");
    }
    const separator = url.includes("?") ? "&" : "?";
    return `${url}${separator}ticket=${encodeURIComponent(ticket)}`;
  }

  function toAbsoluteWsUrl(wsUrl: string) {
    const url = wsUrl.trim();
    if (url.startsWith("ws://") || url.startsWith("wss://")) {
      return url;
    }
    if (url.startsWith("/")) {
      const wsProtocol = window.location.protocol === "https:" ? "wss" : "ws";
      return `${wsProtocol}://${window.location.host}${url}`;
    }
    return url;
  }

  onBeforeUnmount(() => {
    disconnect();
  });

  return {
    endpoint,
    socket,
    isConnected,
    messages,
    connect,
    disconnect,
    sendRaw,
    on,
    off,
  };
}
