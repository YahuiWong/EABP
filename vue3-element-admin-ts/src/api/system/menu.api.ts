import request from "@/utils/request";
import {
  normalizeMenuContract,
  normalizeMenuName,
  normalizeMenuType,
  type MenuForm,
  type MenuQuery,
  type MenuVO,
  type RouteVO,
} from "@/types/api/system/menu";
// 菜单基础URL
const MENU_BASE_URL = "/api/app/menu";

function normalizeMenuTree(nodes: MenuVO[] = []): MenuVO[] {
  return nodes.map((node) => ({
    ...normalizeMenuContract(node),
    children: normalizeMenuTree(node.children ?? []),
  }));
}

function normalizeMenuForm(data: MenuForm): MenuForm {
  return normalizeMenuContract(data);
}

function toMenuPayload(data: MenuForm): Omit<MenuForm, "params"> {
  const { params, ...payload } = data;
  const normalizedPayload = normalizeMenuContract(payload);
  const {
    menuName,
    menuType,
    routerName,
    routerPath,
    permissionCode,
    menuIcon,
    orderNum,
    state,
    name: _name,
    type: _type,
    routeName: _routeName,
    routePath: _routePath,
    perm: _perm,
    icon: _icon,
    sort: _sort,
    enabled: _enabled,
    ...rest
  } = normalizedPayload;

  return {
    ...rest,
    menuName,
    menuType: normalizeMenuType(menuType),
    routerName,
    routerPath,
    permissionCode,
    menuIcon,
    orderNum,
    state,
  };
}

const MenuAPI = {
  /**
   * 获取当前用户的路由列表
   * <p/>
   * 无需传入角色，后端解析token获取角色自行判断是否拥有路由的权限
   *
   * @returns 路由列表
   */
  getRoutes() {
    return request<any, RouteVO[]>({
      url: `/api/app/account/Vue3Router/pure`,
      method: "get",
      silentError: true,
    });
  },

  /**
   * 获取菜单树形列表
   *
   * @param queryParams 查询参数
   * @returns 菜单树形列表
   */
  getList(queryParams: MenuQuery) {
    const menuName =
      normalizeMenuName(queryParams)?.trim() || queryParams.menuName?.trim() || queryParams.keywords?.trim();
    return request<any, MenuVO[]>({
      url: `${MENU_BASE_URL}/list`,
      method: "get",
      params: {
        menuName,
      },
    }).then((data) => normalizeMenuTree(data));
  },

  /**
   * 获取菜单下拉数据源
   *
   * @returns 菜单下拉数据源
   */
  getOptions(onlyParent?: boolean) {
    return request<any, OptionType[]>({
      url: `${MENU_BASE_URL}/options`,
      method: "get",
      params: { onlyParent },
    });
  },

  /**
   * 获取菜单表单数据
   *
   * @param id 菜单ID
   */
  getFormData(id: string) {
    return request<any, MenuForm>({
      url: `${MENU_BASE_URL}/${id}`,
      method: "get",
    }).then((data) => normalizeMenuForm(data));
  },

  /**
   * 添加菜单
   *
   * @param data 菜单表单数据
   * @returns 请求结果
   */
  create(data: MenuForm) {
    return request({
      url: `${MENU_BASE_URL}`,
      method: "post",
      data: toMenuPayload(data),
    });
  },

  /**
   * 修改菜单
   *
   * @param id 菜单ID
   * @param data 菜单表单数据
   * @returns 请求结果
   */
  update(id: string, data: MenuForm) {
    return request({
      url: `${MENU_BASE_URL}/${id}`,
      method: "put",
      data: toMenuPayload(data),
    });
  },

  /**
   * 删除菜单
   *
   * @param id 菜单ID
   * @returns 请求结果
   */
  deleteById(ids: string) {
    return request({
      url: `${MENU_BASE_URL}`,
      method: "delete",
      params: { ids },
    });
  },
};

export default MenuAPI;
export type {
  MenuForm,
  MenuFormParam,
  MenuQuery,
  MenuVO,
  Meta,
  RouteVO,
} from "@/types/api/system/menu";
