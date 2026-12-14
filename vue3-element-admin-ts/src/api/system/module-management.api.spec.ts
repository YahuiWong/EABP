import { describe, expect, it, beforeEach, vi } from "vitest";
import TenantAPI from "@/api/system/tenant.api";
import SettingAPI from "@/api/system/setting.api";
import FeatureAPI from "@/api/system/feature.api";
import LanguageAPI from "@/api/system/language.api";
import NotificationAPI from "@/api/system/notification.api";
import WorkflowAPI from "@/api/system/workflow.api";
import BpmAPI from "@/api/system/bpm.api";
import ReportAPI from "@/api/system/report.api";
import SaasAPI from "@/api/system/saas.api";
import request from "@/utils/request";

vi.mock("@/utils/request", () => ({
  default: vi.fn(),
}));

const mockedRequest = vi.mocked(request);

describe("module management api", () => {
  beforeEach(() => {
    mockedRequest.mockClear();
  });

  it("tenant api should call CRUD/current/statistics endpoints", () => {
    TenantAPI.getPage({ skipCount: 1, maxResultCount: 10 });
    TenantAPI.getCurrent();
    TenantAPI.getStatistics();
    TenantAPI.create({ name: "tenant-a", isActive: true, description: "demo" });
    TenantAPI.update("id-1", { name: "tenant-a", isActive: false, description: "changed" });
    TenantAPI.deleteById("id-1");

    expect(mockedRequest).toHaveBeenNthCalledWith(1, {
      url: "/api/app/tenant-management",
      method: "get",
      params: { skipCount: 1, maxResultCount: 10 },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(2, {
      url: "/api/app/tenant-management/current",
      method: "get",
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(3, {
      url: "/api/app/tenant-management/statistics",
      method: "get",
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(4, {
      url: "/api/app/tenant-management",
      method: "post",
      data: { name: "tenant-a", isActive: true, description: "demo" },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(5, {
      url: "/api/app/tenant-management/id-1",
      method: "put",
      data: { name: "tenant-a", isActive: false, description: "changed" },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(6, {
      url: "/api/app/tenant-management/id-1",
      method: "delete",
    });
  });

  it("feature api should call definition and value endpoints", () => {
    FeatureAPI.createDefinition({
      key: "Portal.EnableChat",
      name: "Enable Chat",
      defaultValue: "true",
      description: "demo",
    });
    FeatureAPI.updateDefinition("id-1", {
      key: "Portal.EnableChat",
      name: "Enable Chat V2",
      defaultValue: "false",
      description: "changed",
    });
    FeatureAPI.deleteDefinition("id-1");
    FeatureAPI.getValues("tenant-1");
    FeatureAPI.setValue({ key: "Portal.UserManagement", value: "true", tenantId: "tenant-1" });

    expect(mockedRequest).toHaveBeenNthCalledWith(1, {
      url: "/api/app/feature-management/definitions",
      method: "post",
      data: { key: "Portal.EnableChat", name: "Enable Chat", defaultValue: "true", description: "demo" },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(2, {
      url: "/api/app/feature-management/definitions/id-1",
      method: "put",
      data: { key: "Portal.EnableChat", name: "Enable Chat V2", defaultValue: "false", description: "changed" },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(3, {
      url: "/api/app/feature-management/definitions/id-1",
      method: "delete",
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(4, {
      url: "/api/app/feature-management/values/tenant-1",
      method: "get",
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(5, {
      url: "/api/app/feature-management/set-value",
      method: "post",
      data: { key: "Portal.UserManagement", value: "true", tenantId: "tenant-1" },
    });
  });

  it("language api should call list and upsert endpoints", () => {
    LanguageAPI.getList("Portal", "en");
    LanguageAPI.upsert({ resource: "Portal", culture: "en", key: "menu.setting", value: "Setting" });

    expect(mockedRequest).toHaveBeenNthCalledWith(1, {
      url: "/api/app/language-management",
      method: "get",
      params: { resource: "Portal", culture: "en" },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(2, {
      url: "/api/app/language-management/upsert",
      method: "post",
      data: { resource: "Portal", culture: "en", key: "menu.setting", value: "Setting" },
    });
  });

  it("notification api should call list and publish endpoints", () => {
    NotificationAPI.getList({ keyword: "upgrade", isPublished: true });
    NotificationAPI.publish("id-1", false);

    expect(mockedRequest).toHaveBeenNthCalledWith(1, {
      url: "/api/app/notification-management",
      method: "get",
      params: { keyword: "upgrade", isPublished: true },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(2, {
      url: "/api/app/notification-management/id-1/publish",
      method: "post",
      params: { isPublished: false },
    });
  });

  it("setting api should call group and setting endpoints", () => {
    SettingAPI.getGroupList();
    SettingAPI.createGroup({ groupName: "系统", groupKey: "system", description: "基础配置", sort: 0 });
    SettingAPI.updateGroup("group-1", { groupName: "系统2", groupKey: "system2", description: "升级", sort: 1 });
    SettingAPI.deleteGroup("group-1");
    SettingAPI.getPage({ skipCount: 1, maxResultCount: 10, scope: 0 });
    SettingAPI.update("id-1", {
      settingName: "站点名称",
      settingKey: "site.name",
      settingValue: "EABP",
      settingType: "string",
      scope: 0,
      isSensitive: false,
    });

    expect(mockedRequest).toHaveBeenNthCalledWith(1, {
      url: "/api/app/setting-management/group-list",
      method: "get",
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(2, {
      url: "/api/app/setting-management/group",
      method: "post",
      data: { groupName: "系统", groupKey: "system", description: "基础配置", sort: 0 },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(3, {
      url: "/api/app/setting-management/group/group-1",
      method: "put",
      data: { groupName: "系统2", groupKey: "system2", description: "升级", sort: 1 },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(4, {
      url: "/api/app/setting-management/group/group-1",
      method: "delete",
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(5, {
      url: "/api/app/setting-management",
      method: "get",
      params: { skipCount: 1, maxResultCount: 10, scope: 0 },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(6, {
      url: "/api/app/setting-management/id-1",
      method: "put",
      data: {
        settingName: "站点名称",
        settingKey: "site.name",
        settingValue: "EABP",
        settingType: "string",
        scope: 0,
        isSensitive: false,
      },
    });
  });

  it("workflow api should call list and delete endpoints", () => {
    WorkflowAPI.getList();
    WorkflowAPI.deleteByKey("leave-approval");

    expect(mockedRequest).toHaveBeenNthCalledWith(1, {
      url: "/api/app/workflow-management",
      method: "get",
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(2, {
      url: "/api/app/workflow-management",
      method: "delete",
      params: { key: "leave-approval" },
    });
  });

  it("bpm api should call list and upsert endpoints", () => {
    BpmAPI.getList();
    BpmAPI.upsert({ key: "expense", name: "费用流程", description: "审批", isEnabled: true });

    expect(mockedRequest).toHaveBeenNthCalledWith(1, {
      url: "/api/app/bpm-management",
      method: "get",
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(2, {
      url: "/api/app/bpm-management/upsert",
      method: "post",
      data: { key: "expense", name: "费用流程", description: "审批", isEnabled: true },
    });
  });

  it("report api should call list and upsert endpoints", () => {
    ReportAPI.getList();
    ReportAPI.upsert({ key: "monthly", name: "月报", description: "经营月报", isEnabled: true });

    expect(mockedRequest).toHaveBeenNthCalledWith(1, {
      url: "/api/app/report-management",
      method: "get",
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(2, {
      url: "/api/app/report-management/upsert",
      method: "post",
      data: { key: "monthly", name: "月报", description: "经营月报", isEnabled: true },
    });
  });

  it("saas api should call plans and quota endpoints", () => {
    SaasAPI.getPlans();
    SaasAPI.upsertPlan({
      code: "pro",
      name: "Pro",
      description: "professional",
      price: 199,
      currency: "CNY",
      billingCycle: "Monthly",
      maxUsers: 50,
      maxStorageGb: 200,
      maxApiCalls: 500000,
      isEnabled: true,
    });
    SaasAPI.getQuotaStatus("tenant-1");

    expect(mockedRequest).toHaveBeenNthCalledWith(1, {
      url: "/api/app/saas-management/plans",
      method: "get",
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(2, {
      url: "/api/app/saas-management/plans/upsert",
      method: "post",
      data: {
        code: "pro",
        name: "Pro",
        description: "professional",
        price: 199,
        currency: "CNY",
        billingCycle: "Monthly",
        maxUsers: 50,
        maxStorageGb: 200,
        maxApiCalls: 500000,
        isEnabled: true,
      },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(3, {
      url: "/api/app/saas-management/usages/quota/tenant-1",
      method: "get",
    });
  });
});
