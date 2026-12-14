import { describe, expect, it } from "vitest";
import { appendWsTicket, parseRealtimeEnvelope, toAbsoluteWsUrl } from "@/utils/realtime-helpers";

describe("realtime manager helpers", () => {
  it("parseRealtimeEnvelope should parse json envelope", () => {
    const result = parseRealtimeEnvelope('{"event":"ReceiveNotice","payload":{"title":"Hello"}}');
    expect(result.event).toBe("ReceiveNotice");
    expect(result.payload).toEqual({ title: "Hello" });
  });

  it("parseRealtimeEnvelope should fallback plain text", () => {
    const result = parseRealtimeEnvelope("plain-message");
    expect(result.event).toBe("message");
    expect(result.payload).toBe("plain-message");
  });

  it("appendWsTicket should append query parameter", () => {
    expect(appendWsTicket("ws://127.0.0.1:19001/ws", "abc"))
      .toBe("ws://127.0.0.1:19001/ws?ticket=abc");
    expect(appendWsTicket("ws://127.0.0.1:19001/ws?x=1", "abc"))
      .toBe("ws://127.0.0.1:19001/ws?x=1&ticket=abc");
  });

  it("toAbsoluteWsUrl should convert relative path", () => {
    const url = toAbsoluteWsUrl("/ws", "127.0.0.1:3000", "http:");
    expect(url).toBe("ws://127.0.0.1:3000/ws");
  });
});
