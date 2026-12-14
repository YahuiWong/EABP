export type PageResult<T> = {
  totalCount: number;
  items: T[];
};

export type ConfigItem = { id: string; configName: string; configKey: string };
export type LanguageItem = { resource: string; culture: string; key: string; value: string };
export type FeatureDefinition = { id: string; key: string; name: string };
export type TenantItem = { id: string; name: string; description?: string | null };
export type CmsCategoryItem = { id: string; name: string; slug: string; entityType: string };
export type CmsPageItem = {
  id: string;
  title: string;
  slug: string;
  content?: string | null;
  status?: number;
  categoryName?: string | null;
};
export type CmsBlogPostItem = {
  id: string;
  blogId: string;
  title: string;
  slug: string;
  content?: string | null;
  blogName?: string | null;
  status?: number;
};
export type NoticeItem = { id: string; title: string; content?: string | null; state?: boolean };
export type UserItem = {
  id: string;
  name?: string;
  userName?: string;
  email?: string;
  nick?: string;
};
export type RoleItem = {
  id?: string;
  roleName?: string;
  roleCode?: string;
  remark?: string;
  dataScope?: number | "ALL" | "CUSTOM" | "DEPT" | "DEPT_FOLLOW" | "USER";
  deptIds?: string[];
};
export type MenuItem = {
  id?: string;
  menuName?: string;
  routerName?: string;
  routerPath?: string;
  component?: string;
  menuType?: number;
  children?: MenuItem[] | null;
};
export type DeptItem = {
  id?: string;
  deptName?: string;
  deptCode?: string;
  children?: DeptItem[] | null;
};
export type OrgUnitItem = {
  id?: string;
  organizationUnitName?: string;
  organizationUnitCode?: string;
  children?: OrgUnitItem[] | null;
};
export type PostItem = { id?: string; postName?: string; postCode?: string; remark?: string };
export type DictTypeItem = { id?: string; dictName?: string; dictType?: string; state?: boolean };
export type DictDataItem = {
  id?: string;
  dictType?: string;
  dictLabel?: string;
  dictValue?: string;
  remark?: string | null;
  state?: boolean;
};
export type ClaimTypeItem = {
  id?: string;
  claimType?: string;
  displayName?: string;
  description?: string | null;
  isRequired?: boolean;
  state?: boolean;
};
export type LoginLogItem = {
  id?: string;
  loginUser?: string;
  loginIp?: string;
  loginLocation?: string;
  browser?: string;
  os?: string;
  logMsg?: string | null;
};
export type OptionNode = { value: string; label: string; children?: OptionNode[] | null };

export function flattenOptions(nodes: OptionNode[] = []): OptionNode[] {
  return nodes.flatMap((node) => [node, ...flattenOptions(node.children ?? [])]);
}

export function flattenMenus(nodes: MenuItem[] = []): MenuItem[] {
  return nodes.flatMap((node) => [node, ...flattenMenus(node.children ?? [])]);
}

export function flattenDepts(nodes: DeptItem[] = []): DeptItem[] {
  return nodes.flatMap((node) => [node, ...flattenDepts(node.children ?? [])]);
}

export function flattenOrgUnits(nodes: OrgUnitItem[] = []): OrgUnitItem[] {
  return nodes.flatMap((node) => [node, ...flattenOrgUnits(node.children ?? [])]);
}

export function createMobile(seed: string) {
  const tail = seed.replace(/\D/g, "").slice(-8).padStart(8, "0");
  return `138${tail}`;
}

export function normalizeRoleDataScope(
  dataScope?: RoleItem["dataScope"],
): number {
  if (typeof dataScope === "number") {
    return dataScope;
  }

  switch (dataScope) {
    case "CUSTOM":
      return 1;
    case "DEPT":
      return 2;
    case "DEPT_FOLLOW":
      return 3;
    case "USER":
      return 4;
    case "ALL":
    default:
      return 0;
  }
}
