import { describe, expect, it, vi } from "vitest";
import {
  buildOauthRedirectUri,
  clearExternalOauthQueryFromLocation,
  getExternalProviderDisplayName,
  readExternalOauthCallbackParams,
} from "./useExternalOauthFlow";

describe("useExternalOauthFlow", () => {
  it("should build oauth redirect uri with provider scene and hash", () => {
    const redirectUri = buildOauthRedirectUri("github", "login", "/login", {
      origin: "http://127.0.0.1:3000",
    });

    expect(redirectUri).toBe(
      "http://127.0.0.1:3000/?oauth_provider=github&oauth_scene=login#/login"
    );
  });

  it("should parse valid oauth callback params", () => {
    expect(
      readExternalOauthCallbackParams(
        "?oauth_provider=wechat&oauth_scene=bind&code=abc123&state=state-1"
      )
    ).toEqual({
      provider: "wechat",
      scene: "bind",
      code: "abc123",
      state: "state-1",
    });
  });

  it("should ignore invalid oauth callback params", () => {
    expect(
      readExternalOauthCallbackParams(
        "?oauth_provider=unknown&oauth_scene=bind&code=abc123&state=state-1"
      )
    ).toBeNull();
  });

  it("should clear oauth query while preserving hash", () => {
    const replaceState = vi.fn();

    clearExternalOauthQueryFromLocation(
      "/profile",
      {
        pathname: "/",
        hash: "#/profile",
      },
      {
        replaceState,
      }
    );

    expect(replaceState).toHaveBeenCalledWith(null, "", "/#/profile");
  });

  it("should expose provider display names", () => {
    expect(getExternalProviderDisplayName("wechat")).toBe("微信");
    expect(getExternalProviderDisplayName("github")).toBe("GitHub");
    expect(getExternalProviderDisplayName("custom")).toBe("custom");
  });
});
