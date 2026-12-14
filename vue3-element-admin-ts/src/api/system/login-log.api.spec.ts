import { beforeEach, describe, expect, it, vi } from "vitest";
import LoginLogAPI from "@/api/system/login-log.api";
import request from "@/utils/request";

vi.mock("@/utils/request", () => ({
  default: vi.fn(),
}));

const mockedRequest = vi.mocked(request);

describe("login log api", () => {
  beforeEach(() => {
    mockedRequest.mockClear();
  });

  it("should keep login log request surface stable", () => {
    LoginLogAPI.getPage({
      loginUser: "sampleuser",
      loginIp: "127.0.0.1",
      skipCount: 0,
      maxResultCount: 20,
    });

    expect(mockedRequest).toHaveBeenCalledWith({
      url: "/api/app/login-log",
      method: "get",
      params: {
        loginUser: "sampleuser",
        loginIp: "127.0.0.1",
        skipCount: 0,
        maxResultCount: 20,
      },
    });
  });
});
