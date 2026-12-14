import { beforeEach, describe, expect, it, vi } from "vitest";
import RealtimeAPI from "@/api/system/realtime.api";
import request from "@/utils/request";

vi.mock("@/utils/request", () => ({
  default: vi.fn(),
}));

const mockedRequest = vi.mocked(request);

describe("realtime api", () => {
  beforeEach(() => {
    mockedRequest.mockClear();
  });

  it("preConnect should call realtime websocket pre-connect endpoint", () => {
    RealtimeAPI.preConnect();

    expect(mockedRequest).toHaveBeenCalledWith({
      url: "/api/app/realtime/ws/pre-connect",
      method: "post",
    });
  });
});
