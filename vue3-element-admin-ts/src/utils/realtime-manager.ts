import RealtimeAPI, { type WebSocketPreConnectResult } from "@/api/system/realtime.api";
import { getAccessToken } from "@/utils/auth";
import {
  appendWsTicket,
  parseRealtimeEnvelope,
  toAbsoluteWsUrl,
  type RealtimeEnvelope,
} from "@/utils/realtime-helpers";

type RealtimeHandler = (message: RealtimeEnvelope) => void;

const DEFAULT_RECONNECT_DELAY = 1000;

class RealtimeManager {
  private socket: WebSocket | null = null;
  private reconnectTimer: number | null = null;
  private heartbeatTimer: number | null = null;
  private connecting = false;
  private manualStop = false;
  private endpoint = import.meta.env.VITE_APP_WS_ENDPOINT || "";

  private readonly handlers = new Map<string, Set<RealtimeHandler>>();
  private readonly reconnectDelay = DEFAULT_RECONNECT_DELAY;

  start() {
    this.manualStop = false;
    if (!getAccessToken()) {
      return;
    }
    if (this.isActive() || this.connecting) {
      return;
    }
    void this.connect();
  }

  stop() {
    this.manualStop = true;
    this.clearReconnectTimer();
    this.stopHeartbeat();
    if (this.socket) {
      this.socket.close();
      this.socket = null;
    }
  }

  on(eventName: string, handler: RealtimeHandler) {
    const handlers = this.handlers.get(eventName) ?? new Set<RealtimeHandler>();
    handlers.add(handler);
    this.handlers.set(eventName, handlers);
  }

  off(eventName: string, handler?: RealtimeHandler) {
    const handlers = this.handlers.get(eventName);
    if (!handlers) {
      return;
    }
    if (!handler) {
      this.handlers.delete(eventName);
      return;
    }
    handlers.delete(handler);
    if (handlers.size === 0) {
      this.handlers.delete(eventName);
    }
  }

  getReadyState() {
    return this.socket?.readyState ?? WebSocket.CLOSED;
  }

  private async connect() {
    this.connecting = true;
    try {
      const preConnect = await RealtimeAPI.preConnect();
      const wsBaseUrl = this.endpoint || preConnect.wsUrl;
      const absoluteWsUrl = toAbsoluteWsUrl(wsBaseUrl);
      const fullWsUrl = appendWsTicket(absoluteWsUrl, preConnect.ticket);

      if (!fullWsUrl) {
        throw new Error("WebSocket endpoint is empty");
      }

      this.socket = new WebSocket(fullWsUrl);
      this.bindSocket(this.socket, preConnect);
    } catch (error) {
      this.connecting = false;
      this.scheduleReconnect();
      throw error;
    }
  }

  private bindSocket(ws: WebSocket, preConnect: WebSocketPreConnectResult) {
    this.endpoint = preConnect.wsUrl || this.endpoint;

    ws.onopen = () => {
      this.connecting = false;
      this.startHeartbeat();
      this.emit({
        event: "system",
        payload: "WebSocket connected",
        timestamp: new Date().toISOString(),
      });
    };

    ws.onmessage = (event: MessageEvent<string>) => {
      const envelope = parseRealtimeEnvelope(event.data);
      this.emit(envelope);
    };

    ws.onerror = () => {
      this.emit({
        event: "system",
        payload: "WebSocket error",
        timestamp: new Date().toISOString(),
      });
    };

    ws.onclose = () => {
      this.connecting = false;
      this.stopHeartbeat();
      this.socket = null;
      this.emit({
        event: "system",
        payload: "WebSocket disconnected",
        timestamp: new Date().toISOString(),
      });
      if (!this.manualStop) {
        this.scheduleReconnect();
      }
    };
  }

  private isActive() {
    return this.socket?.readyState === WebSocket.OPEN || this.socket?.readyState === WebSocket.CONNECTING;
  }

  private scheduleReconnect() {
    if (this.manualStop || !getAccessToken()) {
      return;
    }
    this.clearReconnectTimer();
    this.reconnectTimer = window.setTimeout(() => {
      if (!this.isActive() && !this.connecting) {
        void this.connect();
      }
    }, this.reconnectDelay);
  }

  private clearReconnectTimer() {
    if (this.reconnectTimer !== null) {
      window.clearTimeout(this.reconnectTimer);
      this.reconnectTimer = null;
    }
  }

  private startHeartbeat() {
    this.stopHeartbeat();
    this.heartbeatTimer = window.setInterval(() => {
      if (this.socket?.readyState === WebSocket.OPEN) {
        this.socket.send("ping");
      }
    }, 20000);
  }

  private stopHeartbeat() {
    if (this.heartbeatTimer !== null) {
      window.clearInterval(this.heartbeatTimer);
      this.heartbeatTimer = null;
    }
  }

  private emit(message: RealtimeEnvelope) {
    const handlers = this.handlers.get(message.event);
    handlers?.forEach((handler) => handler(message));
  }
}

const realtimeManager = new RealtimeManager();

export default realtimeManager;
