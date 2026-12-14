import { beforeEach, describe, expect, it, vi } from "vitest";
import TenantAPI from "@/api/system/tenant.api";
import request from "@/utils/request";

vi.mock("@/utils/request", () => ({
  default: vi.fn(),
}));

const mockedRequest = vi.mocked(request);

describe("tenant api", () => {
  beforeEach(() => {
    mockedRequest.mockClear();
  });

  it("should request connection config endpoints", () => {
    TenantAPI.getConnectionConfigList({
      tenantId: "tenant-1",
      serviceName: "admin",
      connectionName: "IdentityManagement",
      isEnabled: true,
    });
    TenantAPI.createConnectionConfig({
      tenantId: "tenant-1",
      serviceName: "admin",
      connectionName: "IdentityManagement",
      connectionString: "Host=127.0.0.1;Database=id_db;",
      dbType: "PostgreSQL",
      isEnabled: true,
      description: "identity db",
    });
    TenantAPI.updateConnectionConfig("cfg-1", {
      serviceName: "admin",
      connectionName: "IdentityManagement",
      connectionString: "Host=127.0.0.1;Database=id_db_v2;",
      dbType: "PostgreSQL",
      isEnabled: true,
      description: "identity db v2",
    });
    TenantAPI.deleteConnectionConfig("cfg-1");

    expect(mockedRequest).toHaveBeenNthCalledWith(1, {
      url: "/api/app/tenant-management/connection-config",
      method: "get",
      params: {
        tenantId: "tenant-1",
        serviceName: "admin",
        connectionName: "IdentityManagement",
        isEnabled: true,
      },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(2, {
      url: "/api/app/tenant-management/connection-config",
      method: "post",
      data: {
        tenantId: "tenant-1",
        serviceName: "admin",
        connectionName: "IdentityManagement",
        connectionString: "Host=127.0.0.1;Database=id_db;",
        dbType: "PostgreSQL",
        isEnabled: true,
        description: "identity db",
      },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(3, {
      url: "/api/app/tenant-management/connection-config/cfg-1",
      method: "put",
      data: {
        serviceName: "admin",
        connectionName: "IdentityManagement",
        connectionString: "Host=127.0.0.1;Database=id_db_v2;",
        dbType: "PostgreSQL",
        isEnabled: true,
        description: "identity db v2",
      },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(4, {
      url: "/api/app/tenant-management/connection-config/cfg-1",
      method: "delete",
    });
  });

  it("should request runtime option and migration endpoints", () => {
    TenantAPI.getRuntimeOptionList({
      tenantId: "tenant-1",
      optionGroup: "Dictionary",
      isEnabled: true,
    });
    TenantAPI.createRuntimeOption({
      tenantId: "tenant-1",
      optionGroup: "Dictionary",
      optionKey: "Timezone",
      optionValue: "Asia/Shanghai",
      isEnabled: true,
      description: "tenant timezone",
    });
    TenantAPI.updateRuntimeOption("opt-1", {
      optionGroup: "Dictionary",
      optionKey: "Timezone",
      optionValue: "UTC",
      isEnabled: true,
      description: "tenant timezone changed",
    });
    TenantAPI.deleteRuntimeOption("opt-1");
    TenantAPI.requestDbMigration({
      tenantId: "tenant-1",
      serviceName: "cms",
      mode: "All",
      moduleNames: ["CmsManagement"],
      targetVersion: "v1.0.0",
    });
    TenantAPI.getDbMigrationSyncRecordPage({
      tenantId: "tenant-1",
      serviceName: "cms",
      status: "Failed",
      skipCount: 1,
      maxResultCount: 10,
    });
    TenantAPI.getDbMigrationSyncRecord("sync-1");
    TenantAPI.retryDbMigration({
      syncRecordId: "sync-1",
      force: true,
    });

    expect(mockedRequest).toHaveBeenNthCalledWith(1, {
      url: "/api/app/tenant-management/runtime-option",
      method: "get",
      params: {
        tenantId: "tenant-1",
        optionGroup: "Dictionary",
        isEnabled: true,
      },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(2, {
      url: "/api/app/tenant-management/runtime-option",
      method: "post",
      data: {
        tenantId: "tenant-1",
        optionGroup: "Dictionary",
        optionKey: "Timezone",
        optionValue: "Asia/Shanghai",
        isEnabled: true,
        description: "tenant timezone",
      },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(3, {
      url: "/api/app/tenant-management/runtime-option/opt-1",
      method: "put",
      data: {
        optionGroup: "Dictionary",
        optionKey: "Timezone",
        optionValue: "UTC",
        isEnabled: true,
        description: "tenant timezone changed",
      },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(4, {
      url: "/api/app/tenant-management/runtime-option/opt-1",
      method: "delete",
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(5, {
      url: "/api/app/tenant-management/db-migration/request",
      method: "post",
      data: {
        tenantId: "tenant-1",
        serviceName: "cms",
        mode: "All",
        moduleNames: ["CmsManagement"],
        targetVersion: "v1.0.0",
      },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(6, {
      url: "/api/app/tenant-management/db-migration/sync-records",
      method: "get",
      params: {
        tenantId: "tenant-1",
        serviceName: "cms",
        status: "Failed",
        skipCount: 1,
        maxResultCount: 10,
      },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(7, {
      url: "/api/app/tenant-management/db-migration/sync-record/sync-1",
      method: "get",
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(8, {
      url: "/api/app/tenant-management/db-migration/retry",
      method: "post",
      data: {
        syncRecordId: "sync-1",
        force: true,
      },
    });
  });
});
