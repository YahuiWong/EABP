import { beforeEach, describe, expect, it, vi } from "vitest";
import LdapAdAPI from "@/api/system/ldap-ad.api";
import request from "@/utils/request";

vi.mock("@/utils/request", () => ({
  default: vi.fn(),
}));

const mockedRequest = vi.mocked(request);

describe("ldap ad api", () => {
  beforeEach(() => {
    mockedRequest.mockClear();
  });

  it("should keep ldap/ad setting request surface stable", () => {
    LdapAdAPI.getGroupTabs();
    LdapAdAPI.getSettings("group-1");
    LdapAdAPI.saveSettings("group-1", [
      { settingKey: "directory.auth.server", settingValue: "ldap://corp.example.com" },
      { settingKey: "directory.auth.port", settingValue: "389" },
    ]);
    LdapAdAPI.testConnection({
      provider: "ldap",
      server: "rabbitmq",
      port: 5672,
      domain: "corp.local",
      bindDn: "cn=admin,dc=corp,dc=local",
      bindPassword: "secret",
    });
    LdapAdAPI.searchUsers({
      keyword: "ldapviewer",
      maxResultCount: 10,
    });

    expect(mockedRequest).toHaveBeenNthCalledWith(1, {
      url: "/api/app/setting-management/tabs",
      method: "get",
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(2, {
      url: "/api/app/setting-management/group/group-1/items",
      method: "get",
      params: {
        scope: 0,
        includeSensitive: true,
      },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(3, {
      url: "/api/app/setting-management/group/group-1/items/batch-set",
      method: "post",
      data: {
        scope: 0,
        items: [
          { settingKey: "directory.auth.server", settingValue: "ldap://corp.example.com" },
          { settingKey: "directory.auth.port", settingValue: "389" },
        ],
      },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(4, {
      url: "/api/app/ldap-ad/test-connection",
      method: "post",
      data: {
        provider: "ldap",
        server: "rabbitmq",
        port: 5672,
        domain: "corp.local",
        bindDn: "cn=admin,dc=corp,dc=local",
        bindPassword: "secret",
      },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(5, {
      url: "/api/app/ldap-ad/search-users",
      method: "post",
      data: {
        keyword: "ldapviewer",
        maxResultCount: 10,
      },
    });
  });
});
