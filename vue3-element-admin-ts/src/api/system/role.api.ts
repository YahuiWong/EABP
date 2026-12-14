import request from "@/utils/request";
import type {
  RoleDataScopeForm,
  RoleForm,
  RolePageQuery,
  RolePageVO,
} from "@/types/api/system/role";
import {
  normalizeRoleDataScope as normalizeRoleDataScopeValue,
  serializeRoleForm,
} from "@/types/api/system/role";

const ROLE_BASE_URL = "/api/app/role";

function normalizeRolePage(role: RolePageVO): RolePageVO {
  return {
    ...role,
    dataScope: normalizeRoleDataScopeValue(role.dataScope),
  };
}

function normalizeRoleForm(role: RoleForm): RoleForm {
  return {
    ...role,
    dataScope: normalizeRoleDataScopeValue(role.dataScope),
  };
}

const RoleAPI = {
  /** 获取角色分页数据 */
  getPage(queryParams?: RolePageQuery) {
    return request<any, PageResult<RolePageVO[]>>({
      url: `${ROLE_BASE_URL}`,
      method: "get",
      params: queryParams,
    }).then((data) => ({
      ...data,
      items: data.items.map((item) => normalizeRolePage(item)),
    }));
  },

  /** 获取角色下拉数据源 */
  getOptions() {
    return request<any, OptionType[]>({
      url: `${ROLE_BASE_URL}/options`,
      method: "get",
    });
  },
  /**
   * 获取角色的菜单ID集合
   *
   * @param roleId 角色ID
   * @returns 角色的菜单ID集合
   */
  getRoleMenuIds(roleId: string) {
    return request<any, string[]>({
      url: `${ROLE_BASE_URL}/menuids/${roleId}`,
      method: "get",
    });
  },

  /**
   * 分配菜单权限
   *
   * @param roleId 角色ID
   * @param data 菜单ID集合
   */
  updateRoleMenus(roleId: string, data: string[]) {
    return request({
      url: `${ROLE_BASE_URL}/menus/${roleId}`,
      method: "put",
      data: data,
    });
  },

  /**
   * 更新角色数据权限
   */
  updateRoleDataScope(data: RoleDataScopeForm) {
    return request({
      url: `${ROLE_BASE_URL}/data-scope`,
      method: "put",
      data,
    });
  },

  /**
   * 获取角色表单数据
   *
   * @param id 角色ID
   * @returns 角色表单数据
   */
  getFormData(id: string) {
    return request<any, RoleForm>({
      url: `${ROLE_BASE_URL}/${id}`,
      method: "get",
    }).then((data) => normalizeRoleForm(data));
  },

  /** 添加角色 */
  create(data: RoleForm) {
    return request({
      url: `${ROLE_BASE_URL}`,
      method: "post",
      data: serializeRoleForm(data),
    });
  },

  /**
   * 更新角色
   *
   * @param id 角色ID
   * @param data 角色表单数据
   */
  update(id: string, data: RoleForm) {
    return request({
      url: `${ROLE_BASE_URL}/${id}`,
      method: "put",
      data: serializeRoleForm(data),
    });
  },

  /**
   * 批量删除角色，多个以英文逗号(,)分割
   *
   * @param ids 角色ID字符串，多个以英文逗号(,)分割
   */
  deleteByIds(ids: string) {
    return request({
      url: `${ROLE_BASE_URL}`,
      method: "delete",
      params: { ids },
    });
  },
};

export default RoleAPI;
export type {
  RoleForm,
  RolePageQuery,
  RolePageVO,
  RoleDataScopeForm,
} from "@/types/api/system/role";
