import { beforeEach, describe, expect, it, vi } from "vitest";
import SettingAPI from "@/api/system/setting.api";
import request from "@/utils/request";

vi.mock("@/utils/request", () => ({
  default: vi.fn(),
}));

const mockedRequest = vi.mocked(request);

describe("setting api", () => {
  beforeEach(() => {
    mockedRequest.mockClear();
  });

  it("should request tabs and group items", () => {
    SettingAPI.getGroupTabs();
    SettingAPI.getGroupItems("group-1", {
      scope: 1,
      scopeKey: "tenant-1",
      includeSensitive: false,
      onlyOverridden: true,
      keyword: "smtp",
    });

    expect(mockedRequest).toHaveBeenNthCalledWith(1, {
      url: "/api/app/setting-management/tabs",
      method: "get",
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(2, {
      url: "/api/app/setting-management/group/group-1/items",
      method: "get",
      params: {
        scope: 1,
        scopeKey: "tenant-1",
        includeSensitive: false,
        onlyOverridden: true,
        keyword: "smtp",
      },
    });
  });

  it("should request batch set and reset endpoints", () => {
    SettingAPI.batchSetGroupItems("group-1", {
      scope: 2,
      scopeKey: "user-1",
      items: [{ settingKey: "Email.Smtp.Password", settingValue: "new-password" }],
    });
    SettingAPI.batchResetGroupItems("group-1", {
      scope: 2,
      scopeKey: "user-1",
      settingKeys: ["Email.Smtp.Password"],
    });

    expect(mockedRequest).toHaveBeenNthCalledWith(1, {
      url: "/api/app/setting-management/group/group-1/items/batch-set",
      method: "post",
      data: {
        scope: 2,
        scopeKey: "user-1",
        items: [{ settingKey: "Email.Smtp.Password", settingValue: "new-password" }],
      },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(2, {
      url: "/api/app/setting-management/group/group-1/items/batch-reset",
      method: "post",
      data: {
        scope: 2,
        scopeKey: "user-1",
        settingKeys: ["Email.Smtp.Password"],
      },
    });
  });
});
