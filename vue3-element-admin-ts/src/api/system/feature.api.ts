import request from "@/utils/request";

const FEATURE_BASE_URL = "/api/app/feature-management";
const HOST_TENANT_ID = "00000000-0000-0000-0000-000000000000";

const FeatureAPI = {
  getDefinitionPage(params: FeatureDefinitionPageQuery) {
    return request<any, PageResult<FeatureDefinitionVO[]>>({
      url: `${FEATURE_BASE_URL}/definitions/page`,
      method: "get",
      params,
    });
  },

  getDefinitions() {
    return request<any, FeatureDefinitionVO[]>({
      url: `${FEATURE_BASE_URL}/definitions`,
      method: "get",
    });
  },

  getDefinition(id: string) {
    return request<any, FeatureDefinitionVO | null>({
      url: `${FEATURE_BASE_URL}/definitions/${id}`,
      method: "get",
    });
  },

  createDefinition(data: FeatureDefinitionForm) {
    return request<any, FeatureDefinitionVO>({
      url: `${FEATURE_BASE_URL}/definitions`,
      method: "post",
      data,
    });
  },

  updateDefinition(id: string, data: FeatureDefinitionForm) {
    return request<any, FeatureDefinitionVO>({
      url: `${FEATURE_BASE_URL}/definitions/${id}`,
      method: "put",
      data,
    });
  },

  deleteDefinition(id: string) {
    return request({
      url: `${FEATURE_BASE_URL}/definitions/${id}`,
      method: "delete",
    });
  },

  getValues(tenantId?: string) {
    const routeTenantId = tenantId || HOST_TENANT_ID;
    return request<any, FeatureValueVO[]>({
      url: `${FEATURE_BASE_URL}/values/${routeTenantId}`,
      method: "get",
    });
  },

  setValue(data: SetFeatureValueForm) {
    return request({
      url: `${FEATURE_BASE_URL}/set-value`,
      method: "post",
      data,
    });
  },

  isEnabled(key: string, tenantId?: string) {
    const routeTenantId = tenantId || HOST_TENANT_ID;
    return request<any, boolean>({
      url: `${FEATURE_BASE_URL}/is-enabled/${routeTenantId}`,
      method: "post",
      params: { key },
    });
  },
};

export default FeatureAPI;

export interface FeatureDefinitionPageQuery extends PageQuery {
  key?: string;
  name?: string;
}

export interface FeatureDefinitionVO {
  id: string;
  key: string;
  name: string;
  description?: string;
  defaultValue: string;
}

export interface FeatureDefinitionForm {
  key: string;
  name: string;
  description?: string;
  defaultValue: string;
}

export interface FeatureValueVO {
  key: string;
  value: string;
  isOverridden: boolean;
  tenantId?: string;
}

export interface SetFeatureValueForm {
  key: string;
  value: string;
  tenantId?: string;
}
