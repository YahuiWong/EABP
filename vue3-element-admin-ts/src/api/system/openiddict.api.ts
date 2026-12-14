import request from "@/utils/request";

const OPENIDDICT_BASE_URL = "/api/app/openiddict-management";

const OpenIddictAPI = {
  getClients(query: OpenIddictClientQuery = {}) {
    return request<any, OpenIddictClientVO[]>({
      url: `${OPENIDDICT_BASE_URL}/clients`,
      method: "get",
      params: query,
    });
  },

  upsertClient(data: UpsertOpenIddictClientForm) {
    return request<any, OpenIddictClientVO>({
      url: `${OPENIDDICT_BASE_URL}/clients/upsert`,
      method: "post",
      data,
    });
  },

  deleteClient(id: string) {
    return request({
      url: `${OPENIDDICT_BASE_URL}/clients/${id}`,
      method: "delete",
    });
  },

  resetClientSecret(data: ResetClientSecretForm) {
    return request<any, string>({
      url: `${OPENIDDICT_BASE_URL}/clients/reset-secret`,
      method: "post",
      data,
    });
  },

  getScopes(query: OpenIddictScopeQuery = {}) {
    return request<any, OpenIddictScopeVO[]>({
      url: `${OPENIDDICT_BASE_URL}/scopes`,
      method: "get",
      params: query,
    });
  },

  upsertScope(data: UpsertOpenIddictScopeForm) {
    return request<any, OpenIddictScopeVO>({
      url: `${OPENIDDICT_BASE_URL}/scopes/upsert`,
      method: "post",
      data,
    });
  },

  deleteScope(id: string) {
    return request({
      url: `${OPENIDDICT_BASE_URL}/scopes/${id}`,
      method: "delete",
    });
  },
};

export default OpenIddictAPI;

export interface OpenIddictClientVO {
  id: string;
  clientId: string;
  clientName: string;
  clientType: number;
  redirectUris: string[];
  postLogoutRedirectUris: string[];
  permissions: string[];
  allowedScopes: string[];
  allowAuthorizationCode: boolean;
  allowClientCredentials: boolean;
  allowPassword: boolean;
  allowRefreshToken: boolean;
  accessTokenLifetimeSeconds: number;
  refreshTokenLifetimeSeconds: number;
  isActive: boolean;
  lastModificationTime: string;
}

export interface OpenIddictClientQuery {
  keyword?: string;
  isActive?: boolean;
}

export interface UpsertOpenIddictClientForm {
  id?: string;
  clientId: string;
  clientName: string;
  clientSecret?: string;
  clientType: number;
  redirectUris?: string[];
  postLogoutRedirectUris?: string[];
  permissions?: string[];
  allowedScopes?: string[];
  allowAuthorizationCode: boolean;
  allowClientCredentials: boolean;
  allowPassword: boolean;
  allowRefreshToken: boolean;
  accessTokenLifetimeSeconds: number;
  refreshTokenLifetimeSeconds: number;
  isActive: boolean;
}

export interface ResetClientSecretForm {
  clientId: string;
  secretLength?: number;
}

export interface OpenIddictScopeVO {
  id: string;
  name: string;
  displayName: string;
  description?: string;
  resources: string[];
  isEnabled: boolean;
  lastModificationTime: string;
}

export interface OpenIddictScopeQuery {
  keyword?: string;
  isEnabled?: boolean;
}

export interface UpsertOpenIddictScopeForm {
  id?: string;
  name: string;
  displayName: string;
  description?: string;
  resources?: string[];
  isEnabled: boolean;
}
