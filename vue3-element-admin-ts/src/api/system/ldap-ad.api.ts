import request from "@/utils/request";

const SETTING_BASE_URL = "/api/app/setting-management";
export const LDAP_AD_GROUP_KEY = "directory-auth";

export interface LdapAdSettingItemVO {
  definitionId: string;
  settingName: string;
  settingKey: string;
  settingType?: string;
  displayName?: string;
  description?: string;
  defaultValue?: string;
  effectiveValue: string;
  currentValue?: string;
  isSensitive: boolean;
  isValueMasked: boolean;
  hasOverride: boolean;
  orderNum: number;
}

export interface LdapAdSettingGroupVO {
  id: string;
  groupKey: string;
  groupName: string;
  description?: string;
}

export interface LdapAdTestConnectionInput {
  provider: string;
  server: string;
  port: number;
  domain: string;
  bindDn: string;
  bindPassword: string;
}

export interface LdapAdTestConnectionResult {
  isReachable: boolean;
  isBindValidated: boolean;
  resolvedHost: string;
  port: number;
  latencyMs: number;
  message: string;
}

export interface LdapAdSearchUsersInput {
  keyword: string;
  maxResultCount: number;
}

export interface LdapAdSearchUserVO {
  account: string;
  displayName: string;
  email: string;
  principalName: string;
  distinguishedName: string;
  mappingStatus: string;
  mappingMessage: string;
  localUserId?: string;
  localUserName: string;
}

const LdapAdAPI = {
  getGroupTabs() {
    return request<any, LdapAdSettingGroupVO[]>({
      url: `${SETTING_BASE_URL}/tabs`,
      method: "get",
    });
  },

  getSettings(groupId: string) {
    return request<any, { id: string; groupKey: string; groupName: string; items: LdapAdSettingItemVO[] }>({
      url: `${SETTING_BASE_URL}/group/${groupId}/items`,
      method: "get",
      params: {
        scope: 0,
        includeSensitive: true,
      },
    });
  },

  saveSettings(groupId: string, items: Array<{ settingKey: string; settingValue: string }>) {
    return request<any, { affectedCount: number }>({
      url: `${SETTING_BASE_URL}/group/${groupId}/items/batch-set`,
      method: "post",
      data: {
        scope: 0,
        items,
      },
    });
  },

  testConnection(data: LdapAdTestConnectionInput) {
    return request<any, LdapAdTestConnectionResult>({
      url: "/api/app/ldap-ad/test-connection",
      method: "post",
      data,
    });
  },

  searchUsers(data: LdapAdSearchUsersInput) {
    return request<any, LdapAdSearchUserVO[]>({
      url: "/api/app/ldap-ad/search-users",
      method: "post",
      data,
    });
  },
};

export default LdapAdAPI;
