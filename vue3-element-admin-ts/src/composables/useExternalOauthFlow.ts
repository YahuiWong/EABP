export type ExternalProvider = "wechat" | "github";
export type ExternalOauthScene = "login" | "bind";
export type ExternalOauthTargetHash = "/login" | "/profile";

type LocationLike = {
  origin: string;
  pathname: string;
  search: string;
  hash: string;
};

type HistoryLike = {
  replaceState(
    data: unknown,
    unused: string,
    url?: string | URL | null
  ): void;
};

export type ExternalOauthCallbackParams = {
  provider: ExternalProvider;
  scene: ExternalOauthScene;
  code: string;
  state: string;
};

const EXTERNAL_PROVIDER_DISPLAY_NAMES: Record<ExternalProvider, string> = {
  wechat: "微信",
  github: "GitHub",
};

export function isExternalProvider(value: string | null | undefined): value is ExternalProvider {
  return value === "wechat" || value === "github";
}

export function isExternalOauthScene(value: string | null | undefined): value is ExternalOauthScene {
  return value === "login" || value === "bind";
}

export function getExternalProviderDisplayName(provider: string): string {
  return isExternalProvider(provider) ? EXTERNAL_PROVIDER_DISPLAY_NAMES[provider] : provider;
}

export function buildOauthRedirectUri(
  provider: ExternalProvider,
  scene: ExternalOauthScene,
  targetHash: ExternalOauthTargetHash,
  locationLike: Pick<LocationLike, "origin"> = window.location
): string {
  return `${locationLike.origin}/?oauth_provider=${provider}&oauth_scene=${scene}#${targetHash}`;
}

export function readExternalOauthCallbackParams(
  search: string = window.location.search
): ExternalOauthCallbackParams | null {
  const params = new URLSearchParams(search);
  const provider = params.get("oauth_provider");
  const scene = params.get("oauth_scene");
  const code = params.get("code");
  const state = params.get("state");

  if (!isExternalProvider(provider) || !isExternalOauthScene(scene) || !code || !state) {
    return null;
  }

  return {
    provider,
    scene,
    code,
    state,
  };
}

export function clearExternalOauthQueryFromLocation(
  defaultHash: ExternalOauthTargetHash,
  locationLike: Pick<LocationLike, "pathname" | "hash"> = window.location,
  historyLike: HistoryLike = window.history
): void {
  const hash = locationLike.hash || `#${defaultHash}`;
  historyLike.replaceState(null, "", `${locationLike.pathname}${hash}`);
}
