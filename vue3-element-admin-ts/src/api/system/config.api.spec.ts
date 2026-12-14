import { beforeEach, describe, expect, it, vi } from "vitest";
import ConfigAPI from "@/api/system/config.api";
import request from "@/utils/request";

vi.mock("@/utils/request", () => ({
  default: vi.fn(),
}));

const mockedRequest = vi.mocked(request);

describe("config api", () => {
  beforeEach(() => {
    mockedRequest.mockClear();
  });

  it("should request config crud endpoints with stable surface", () => {
    ConfigAPI.getPage({ skipCount: 1, maxResultCount: 10, keywords: "smtp" });
    ConfigAPI.getFormData("config-1");
    ConfigAPI.create({
      configName: "SMTP Host",
      configKey: "Email.Smtp.Host",
      configValue: "smtp.example.com",
      configType: "Y",
      orderNum: 1,
    });
    ConfigAPI.update("config-1", {
      configName: "SMTP Host",
      configKey: "Email.Smtp.Host",
      configValue: "smtp.internal",
      configType: "Y",
      orderNum: 2,
    });
    ConfigAPI.deleteByIds("config-1,config-2");

    expect(mockedRequest).toHaveBeenNthCalledWith(1, {
      url: "/api/app/config",
      method: "get",
      params: { skipCount: 1, maxResultCount: 10, keywords: "smtp" },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(2, {
      url: "/api/app/config/config-1",
      method: "get",
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(3, {
      url: "/api/app/config",
      method: "post",
      data: {
        configName: "SMTP Host",
        configKey: "Email.Smtp.Host",
        configValue: "smtp.example.com",
        configType: "Y",
        orderNum: 1,
      },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(4, {
      url: "/api/app/config/config-1",
      method: "put",
      data: {
        configName: "SMTP Host",
        configKey: "Email.Smtp.Host",
        configValue: "smtp.internal",
        configType: "Y",
        orderNum: 2,
      },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(5, {
      url: "/api/app/config",
      method: "delete",
      params: { ids: "config-1,config-2" },
    });
  });
});
