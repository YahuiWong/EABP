import { beforeEach, describe, expect, it, vi } from "vitest";
import OpenIddictAPI from "@/api/system/openiddict.api";
import request from "@/utils/request";

vi.mock("@/utils/request", () => ({
  default: vi.fn(),
}));

const mockedRequest = vi.mocked(request);

describe("openiddict api", () => {
  beforeEach(() => {
    mockedRequest.mockClear();
  });

  it("should call client endpoints", () => {
    OpenIddictAPI.getClients({ keyword: "portal", isActive: true });
    OpenIddictAPI.upsertClient({
      clientId: "portal",
      clientName: "Portal",
      clientType: 0,
      clientSecret: "secret",
      permissions: ["openid"],
      allowedScopes: ["portal.api"],
      allowAuthorizationCode: true,
      allowClientCredentials: false,
      allowPassword: false,
      allowRefreshToken: true,
      accessTokenLifetimeSeconds: 3600,
      refreshTokenLifetimeSeconds: 2592000,
      isActive: true,
    });
    OpenIddictAPI.resetClientSecret({ clientId: "id-1", secretLength: 24 });

    expect(mockedRequest).toHaveBeenNthCalledWith(1, {
      url: "/api/app/openiddict-management/clients",
      method: "get",
      params: { keyword: "portal", isActive: true },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(2, {
      url: "/api/app/openiddict-management/clients/upsert",
      method: "post",
      data: {
        clientId: "portal",
        clientName: "Portal",
        clientType: 0,
        clientSecret: "secret",
        permissions: ["openid"],
        allowedScopes: ["portal.api"],
        allowAuthorizationCode: true,
        allowClientCredentials: false,
        allowPassword: false,
        allowRefreshToken: true,
        accessTokenLifetimeSeconds: 3600,
        refreshTokenLifetimeSeconds: 2592000,
        isActive: true,
      },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(3, {
      url: "/api/app/openiddict-management/clients/reset-secret",
      method: "post",
      data: { clientId: "id-1", secretLength: 24 },
    });
  });

  it("should call scope endpoints", () => {
    OpenIddictAPI.getScopes({ keyword: "api", isEnabled: true });
    OpenIddictAPI.upsertScope({
      name: "eabp.api",
      displayName: "EABP API",
      resources: ["gateway"],
      isEnabled: true,
    });

    expect(mockedRequest).toHaveBeenNthCalledWith(1, {
      url: "/api/app/openiddict-management/scopes",
      method: "get",
      params: { keyword: "api", isEnabled: true },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(2, {
      url: "/api/app/openiddict-management/scopes/upsert",
      method: "post",
      data: {
        name: "eabp.api",
        displayName: "EABP API",
        resources: ["gateway"],
        isEnabled: true,
      },
    });
  });
});
