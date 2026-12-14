import request from "@/utils/request";

const SETTING_BASE_URL = "/api/app/setting-management";

const SettingAPI = {
  getGroupList() {
    return request<any, SettingGroupVO[]>({
      url: `${SETTING_BASE_URL}/group-list`,
      method: "get",
    });
  },

  getGroupTabs() {
    return request<any, SettingGroupTabVO[]>({
      url: `${SETTING_BASE_URL}/tabs`,
      method: "get",
    });
  },

  createGroup(data: SettingGroupForm) {
    return request<any, SettingGroupVO>({
      url: `${SETTING_BASE_URL}/group`,
      method: "post",
      data,
    });
  },

  updateGroup(id: string, data: SettingGroupForm) {
    return request<any, SettingGroupVO>({
      url: `${SETTING_BASE_URL}/group/${id}`,
      method: "put",
      data,
    });
  },

  deleteGroup(id: string) {
    return request({
      url: `${SETTING_BASE_URL}/group/${id}`,
      method: "delete",
    });
  },

  getGroupItems(groupId: string, params: SettingGroupResolveQuery) {
    return request<any, SettingGroupResolvedVO>({
      url: `${SETTING_BASE_URL}/group/${groupId}/items`,
      method: "get",
      params,
    });
  },

  batchSetGroupItems(groupId: string, data: SettingGroupBatchSetForm) {
    return request<any, SettingBatchResultVO>({
      url: `${SETTING_BASE_URL}/group/${groupId}/items/batch-set`,
      method: "post",
      data,
    });
  },

  batchResetGroupItems(groupId: string, data: SettingGroupBatchResetForm) {
    return request<any, SettingBatchResultVO>({
      url: `${SETTING_BASE_URL}/group/${groupId}/items/batch-reset`,
      method: "post",
      data,
    });
  },

  getPage(params: SettingPageQuery) {
    return request<any, PageResult<SettingVO[]>>({
      url: SETTING_BASE_URL,
      method: "get",
      params,
    });
  },

  create(data: SettingForm) {
    return request<any, SettingVO>({
      url: SETTING_BASE_URL,
      method: "post",
      data,
    });
  },

  update(id: string, data: SettingForm) {
    return request<any, SettingVO>({
      url: `${SETTING_BASE_URL}/${id}`,
      method: "put",
      data,
    });
  },

  deleteById(id: string) {
    return request({
      url: `${SETTING_BASE_URL}/${id}`,
      method: "delete",
    });
  },
};

export default SettingAPI;

export interface SettingPageQuery extends PageQuery {
  settingName?: string;
  settingKey?: string;
  groupId?: string;
  scope?: number;
  scopeKey?: string;
}

export interface SettingVO {
  id: string;
  settingName: string;
  settingKey: string;
  settingValue: string;
  settingType?: string;
  groupId: string;
  groupName: string;
  scope: number;
  scopeKey?: string;
  isSensitive: boolean;
  displayName?: string;
  description?: string;
  defaultValue?: string;
  isInherited: boolean;
  isVisibleToClients: boolean;
  allowedScopes?: string;
  orderNum: number;
}

export interface SettingForm {
  settingName: string;
  settingKey: string;
  settingValue: string;
  settingType?: string;
  groupId?: string;
  scope: number;
  scopeKey?: string;
  isSensitive: boolean;
  displayName?: string;
  description?: string;
  defaultValue?: string;
  isInherited?: boolean;
  isVisibleToClients?: boolean;
  allowedScopes?: string;
  orderNum?: number;
}

export interface SettingGroupVO {
  id: string;
  groupName: string;
  groupKey: string;
  description?: string;
  sort: number;
  creationTime: string;
}

export interface SettingGroupTabVO {
  id: string;
  groupName: string;
  groupKey: string;
  description?: string;
  sort: number;
  definitionCount: number;
}

export interface SettingGroupForm {
  groupName: string;
  groupKey: string;
  description?: string;
  sort: number;
}

export interface SettingGroupResolveQuery {
  scope: number;
  scopeKey?: string;
  tenantScopeKey?: string;
  includeSensitive?: boolean;
  onlyOverridden?: boolean;
  keyword?: string;
}

export interface SettingResolvedItemVO {
  definitionId: string;
  settingName: string;
  settingKey: string;
  settingType?: string;
  displayName?: string;
  description?: string;
  defaultValue?: string;
  effectiveValue: string;
  currentValue?: string;
  valueSource: number;
  hasOverride: boolean;
  isSensitive: boolean;
  isValueMasked: boolean;
  isInherited: boolean;
  isVisibleToClients: boolean;
  allowedScopes?: string;
  orderNum: number;
}

export interface SettingGroupResolvedVO {
  id: string;
  groupName: string;
  groupKey: string;
  scope: number;
  scopeKey?: string;
  items: SettingResolvedItemVO[];
}

export interface SettingGroupBatchSetForm {
  scope: number;
  scopeKey?: string;
  items: Array<{
    settingKey: string;
    settingValue: string;
  }>;
}

export interface SettingGroupBatchResetForm {
  scope: number;
  scopeKey?: string;
  settingKeys: string[];
}

export interface SettingBatchResultVO {
  affectedCount: number;
}
