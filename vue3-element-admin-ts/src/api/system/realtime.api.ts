import request from "@/utils/request";

export interface WebSocketPreConnectResult {
  ticket: string;
  wsUrl: string;
  expiresInSeconds: number;
  expiresAt: string;
}

const REALTIME_WS_BASE_URL = "/api/app/realtime/ws";

const RealtimeAPI = {
  preConnect() {
    return request<any, WebSocketPreConnectResult>({
      url: `${REALTIME_WS_BASE_URL}/pre-connect`,
      method: "post",
    });
  },
};

export default RealtimeAPI;
