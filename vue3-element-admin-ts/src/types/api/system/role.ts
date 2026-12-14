export type RoleDataScopeKey = "ALL" | "CUSTOM" | "DEPT" | "DEPT_FOLLOW" | "USER";
export type RoleDataScopeValue = number | RoleDataScopeKey;

const ROLE_DATA_SCOPE_MAP: Record<RoleDataScopeKey, number> = {
  ALL: 0,
  CUSTOM: 1,
  DEPT: 2,
  DEPT_FOLLOW: 3,
  USER: 4,
};

export function normalizeRoleDataScope(dataScope?: RoleDataScopeValue | null): number {
  if (typeof dataScope === "number") {
    return dataScope;
  }

  if (dataScope && dataScope in ROLE_DATA_SCOPE_MAP) {
    return ROLE_DATA_SCOPE_MAP[dataScope as RoleDataScopeKey];
  }

  return ROLE_DATA_SCOPE_MAP.ALL;
}

export function serializeRoleForm(role: RoleForm): RoleForm {
  return {
    ...role,
    dataScope: normalizeRoleDataScope(role.dataScope),
  };
}

/** 角色分页查询参数 */
export interface RolePageQuery extends PageQuery {
  /** 搜索关键字 */
  keywords?: string;
}

/** 角色分页对象 */
export interface RolePageVO {
  creationTime?: Date;
  creatorId?: null;
  roleName?: string;
  roleCode?: string;
  remark?: string;
  dataScope?: RoleDataScopeValue;
  state?: boolean;
  orderNum?: number;
  id?: string;
}

/** 角色表单对象 */
export interface RoleForm {
  creationTime?: Date;
  creatorId?: null;
  roleName?: string;
  roleCode?: string;
  remark?: string;
  dataScope?: RoleDataScopeValue;
  state?: boolean;
  orderNum?: number;
  id?: string;
  deptIds?: string[];
  menuIds?: string[];
}

export interface RoleDataScopeForm {
  roleId: string;
  dataScope: number;
  deptIds?: string[];
}
