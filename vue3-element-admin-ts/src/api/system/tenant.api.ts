import request from "@/utils/request";

const TENANT_BASE_URL = "/api/app/tenant-management";

const TenantAPI = {
  getPage(params: TenantPageQuery) {
    return request<any, PageResult<TenantVO[]>>({
      url: TENANT_BASE_URL,
      method: "get",
      params,
    });
  },

  getById(id: string) {
    return request<any, TenantVO | null>({
      url: `${TENANT_BASE_URL}/${id}`,
      method: "get",
    });
  },

  getCurrent() {
    return request<any, TenantVO | null>({
      url: `${TENANT_BASE_URL}/current`,
      method: "get",
    });
  },

  getStatistics() {
    return request<any, TenantStatisticsVO>({
      url: `${TENANT_BASE_URL}/statistics`,
      method: "get",
    });
  },

  create(data: TenantForm) {
    return request<any, TenantVO>({
      url: TENANT_BASE_URL,
      method: "post",
      data,
    });
  },

  update(id: string, data: TenantForm) {
    return request<any, TenantVO>({
      url: `${TENANT_BASE_URL}/${id}`,
      method: "put",
      data,
    });
  },

  deleteById(id: string) {
    return request({
      url: `${TENANT_BASE_URL}/${id}`,
      method: "delete",
    });
  },

  getConnectionConfigList(params: TenantConnectionConfigQuery) {
    return request<any, TenantConnectionConfigVO[]>({
      url: `${TENANT_BASE_URL}/connection-config`,
      method: "get",
      params,
    });
  },

  createConnectionConfig(data: TenantConnectionConfigCreateForm) {
    return request<any, TenantConnectionConfigVO>({
      url: `${TENANT_BASE_URL}/connection-config`,
      method: "post",
      data,
    });
  },

  updateConnectionConfig(id: string, data: TenantConnectionConfigUpdateForm) {
    return request<any, TenantConnectionConfigVO>({
      url: `${TENANT_BASE_URL}/connection-config/${id}`,
      method: "put",
      data,
    });
  },

  deleteConnectionConfig(id: string) {
    return request({
      url: `${TENANT_BASE_URL}/connection-config/${id}`,
      method: "delete",
    });
  },

  validateConnectionConfig(params: TenantConnectionValidationQuery) {
    return request<any, TenantConnectionValidationVO>({
      url: `${TENANT_BASE_URL}/connection-config/validate`,
      method: "get",
      params,
    });
  },

  getRuntimeOptionList(params: TenantRuntimeOptionQuery) {
    return request<any, TenantRuntimeOptionVO[]>({
      url: `${TENANT_BASE_URL}/runtime-option`,
      method: "get",
      params,
    });
  },

  createRuntimeOption(data: TenantRuntimeOptionCreateForm) {
    return request<any, TenantRuntimeOptionVO>({
      url: `${TENANT_BASE_URL}/runtime-option`,
      method: "post",
      data,
    });
  },

  updateRuntimeOption(id: string, data: TenantRuntimeOptionUpdateForm) {
    return request<any, TenantRuntimeOptionVO>({
      url: `${TENANT_BASE_URL}/runtime-option/${id}`,
      method: "put",
      data,
    });
  },

  deleteRuntimeOption(id: string) {
    return request({
      url: `${TENANT_BASE_URL}/runtime-option/${id}`,
      method: "delete",
    });
  },

  requestDbMigration(data: TenantDbMigrationRequestForm) {
    return request<any, TenantDbMigrationRequestResult>({
      url: `${TENANT_BASE_URL}/db-migration/request`,
      method: "post",
      data,
    });
  },

  getDbMigrationSyncRecordPage(params: TenantDbMigrationSyncRecordQuery) {
    return request<any, PageResult<TenantDbMigrationSyncRecordVO[]>>({
      url: `${TENANT_BASE_URL}/db-migration/sync-records`,
      method: "get",
      params,
    });
  },

  getDbMigrationSyncRecord(id: string) {
    return request<any, TenantDbMigrationSyncRecordVO | null>({
      url: `${TENANT_BASE_URL}/db-migration/sync-record/${id}`,
      method: "get",
    });
  },

  retryDbMigration(data: TenantDbMigrationRetryForm) {
    return request<any, TenantDbMigrationRequestResult>({
      url: `${TENANT_BASE_URL}/db-migration/retry`,
      method: "post",
      data,
    });
  },
};

export default TenantAPI;

export interface TenantPageQuery extends PageQuery {
  name?: string;
  isActive?: boolean;
}

export interface TenantVO {
  id: string;
  name: string;
  isActive: boolean;
  description?: string;
  creationTime: string;
  lastModificationTime?: string;
}

export interface TenantForm {
  name: string;
  isActive: boolean;
  description?: string;
}

export interface TenantStatisticsVO {
  totalCount: number;
  activeCount: number;
}

export interface TenantConnectionConfigQuery {
  tenantId: string;
  serviceName?: string;
  connectionName?: string;
  isEnabled?: boolean;
}

export interface TenantConnectionConfigVO {
  id: string;
  tenantId: string;
  serviceName?: string;
  connectionName: string;
  connectionString: string;
  dbType?: string;
  isEnabled: boolean;
  description?: string;
  creationTime: string;
  lastModificationTime?: string;
}

export interface TenantConnectionConfigCreateForm {
  tenantId: string;
  serviceName?: string;
  connectionName: string;
  connectionString: string;
  dbType?: string;
  isEnabled: boolean;
  description?: string;
}

export interface TenantConnectionConfigUpdateForm {
  serviceName?: string;
  connectionName: string;
  connectionString: string;
  dbType?: string;
  isEnabled: boolean;
  description?: string;
}

export interface TenantRuntimeOptionQuery {
  tenantId: string;
  optionGroup?: string;
  isEnabled?: boolean;
}

export interface TenantRuntimeOptionVO {
  id: string;
  tenantId: string;
  optionGroup: string;
  optionKey: string;
  optionValue: string;
  isEnabled: boolean;
  description?: string;
  creationTime: string;
  lastModificationTime?: string;
}

export interface TenantRuntimeOptionCreateForm {
  tenantId: string;
  optionGroup: string;
  optionKey: string;
  optionValue: string;
  isEnabled: boolean;
  description?: string;
}

export interface TenantRuntimeOptionUpdateForm {
  optionGroup: string;
  optionKey: string;
  optionValue: string;
  isEnabled: boolean;
  description?: string;
}

export interface TenantDbMigrationRequestForm {
  tenantId: string;
  serviceName: string;
  mode: "All" | "CodeFirst" | "Script";
  moduleNames: string[];
  targetVersion?: string;
}

export interface TenantDbMigrationRequestResult {
  syncRecordId: string;
  requestId: string;
  tenantId: string;
  serviceName: string;
  mode: string;
  requestedAt: string;
  retryCount: number;
  retryOfRequestId?: string;
}

export interface TenantDbMigrationSyncRecordQuery extends PageQuery {
  tenantId?: string;
  serviceName?: string;
  status?: "Pending" | "Running" | "Succeeded" | "Failed";
}

export interface TenantDbMigrationSyncRecordVO {
  id: string;
  requestId: string;
  tenantId: string;
  serviceName: string;
  mode: string;
  moduleNames: string[];
  targetVersion?: string;
  currentVersion?: string;
  status: "Pending" | "Running" | "Succeeded" | "Failed";
  retryCount: number;
  retryOfRequestId?: string;
  triggeredBy?: string;
  requestedAt: string;
  startedAt?: string;
  completedAt?: string;
  lastStage?: string;
  lastMessage?: string;
  lastError?: string;
  lastModificationTime?: string;
}

export interface TenantDbMigrationRetryForm {
  syncRecordId: string;
  force?: boolean;
}

export interface TenantConnectionValidationQuery {
  tenantId: string;
  serviceName: string;
  connectionName?: string;
}

export interface TenantConnectionValidationVO {
  isValid: boolean;
  message?: string;
  serviceName: string;
  connectionName: string;
  dbType?: string;
}
