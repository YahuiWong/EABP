import { MenuTypeEnum } from "@/enums/system/menu.enum";

export type MenuTypeKey = "Catalogue" | "Menu" | "Component" | "EXTLINK";
export type MenuTypeValue = number | MenuTypeKey;
export const ROOT_MENU_ID = "00000000-0000-0000-0000-000000000000";

type MenuContractLike = {
  menuName?: string;
  name?: string;
  menuType?: MenuTypeValue;
  type?: MenuTypeValue;
  routerName?: string;
  routeName?: string;
  routerPath?: string;
  routePath?: string;
  permissionCode?: string;
  perm?: string;
  menuIcon?: string;
  icon?: string;
  orderNum?: number;
  sort?: number;
  state?: boolean;
  enabled?: boolean;
};

export function normalizeMenuType(menuType?: MenuTypeValue): number | undefined {
  if (typeof menuType === "number") {
    return menuType;
  }

  switch (menuType) {
    case "Catalogue":
      return MenuTypeEnum.CATALOG;
    case "Menu":
      return MenuTypeEnum.MENU;
    case "Component":
      return MenuTypeEnum.BUTTON;
    case "EXTLINK":
      return MenuTypeEnum.EXTLINK;
    default:
      return menuType;
  }
}

export function normalizeMenuName<T extends MenuContractLike>(data: T): string | undefined {
  return data.menuName ?? data.name;
}

export function normalizeMenuRouteName<T extends MenuContractLike>(data: T): string | undefined {
  return data.routerName ?? data.routeName;
}

export function normalizeMenuRoutePath<T extends MenuContractLike>(data: T): string | undefined {
  return data.routerPath ?? data.routePath;
}

export function normalizeMenuPermissionCode<T extends MenuContractLike>(
  data: T
): string | undefined {
  return data.permissionCode ?? data.perm;
}

export function normalizeMenuIcon<T extends MenuContractLike>(data: T): string | undefined {
  return data.menuIcon ?? data.icon;
}

export function normalizeMenuSort<T extends MenuContractLike>(data: T): number | undefined {
  return data.orderNum ?? data.sort;
}

export function normalizeMenuState<T extends MenuContractLike>(data: T): boolean | undefined {
  return data.state ?? data.enabled;
}

export function normalizeMenuContract<T extends MenuContractLike>(data: T): T & MenuContractLike {
  const normalizedType = normalizeMenuType(data.type ?? data.menuType);
  const name = normalizeMenuName(data);
  const routeName = normalizeMenuRouteName(data);
  const routePath = normalizeMenuRoutePath(data);
  const permissionCode = normalizeMenuPermissionCode(data);
  const icon = normalizeMenuIcon(data);
  const orderNum = normalizeMenuSort(data);
  const state = normalizeMenuState(data);

  return {
    ...data,
    name,
    menuName: name,
    type: normalizedType,
    menuType: normalizedType,
    routeName,
    routerName: routeName,
    routePath,
    routerPath: routePath,
    perm: permissionCode,
    permissionCode,
    icon,
    menuIcon: icon,
    sort: orderNum,
    orderNum,
    enabled: state,
    state,
  };
}

export function createDefaultMenuForm(): MenuForm {
  return {
    id: undefined,
    parentId: ROOT_MENU_ID,
    state: true,
    visible: true,
    orderNum: 1,
    menuType: MenuTypeEnum.MENU,
    keepAlive: true,
    query: "",
    alwaysShow: false,
    params: [],
  };
}

/** 菜单查询参数 */
export interface MenuQuery {
  /** 搜索关键字 */
  keywords?: string;
  /** 清晰别名，前端内部优先使用 */
  name?: string;
  /** 菜单名称（后端参数） */
  menuName?: string;
}

/** 菜单表单路由参数对象 */
export interface MenuFormParam {
  key: string;
  value: string;
}

/** 菜单视图对象 */
export interface MenuVO {
  /** 子菜单 */
  children?: MenuVO[];
  isDeleted?: boolean;
  creationTime?: Date;
  lastModificationTime?: Date;
  orderNum?: number;
  sort?: number;
  state?: boolean;
  enabled?: boolean;
  menuName?: string;
  name?: string;
  routerName?: string;
  routeName?: string;
  menuType?: MenuTypeValue;
  type?: MenuTypeValue;
  permissionCode?: string;
  perm?: string;
  parentId?: string;
  menuIcon?: string;
  icon?: string;
  routerPath?: string;
  routePath?: string;
  keepAlive?: boolean;
  visible?: boolean;
  remark?: string;
  component?: string;
  query?: string;
  creatorId?: string;
  lastModifierId?: string;
  redirect?: string;
  alwaysShow?: boolean;
  id?: string;
}

/** 菜单表单对象 */
export interface MenuForm {
  isDeleted?: boolean;
  creationTime?: Date;
  lastModificationTime?: Date;
  orderNum?: number;
  sort?: number;
  state?: boolean;
  enabled?: boolean;
  menuName?: string;
  name?: string;
  routerName?: string;
  routeName?: string;
  menuType?: MenuTypeValue;
  type?: MenuTypeValue;
  permissionCode?: string;
  perm?: string;
  parentId?: string;
  menuIcon?: string;
  icon?: string;
  routerPath?: string;
  routePath?: string;
  keepAlive?: boolean;
  visible?: boolean;
  remark?: string;
  component?: string;
  query?: string;
  creatorId?: string;
  lastModifierId?: string;
  redirect?: string;
  alwaysShow?: boolean;
  params?: MenuFormParam[];
  id?: string;
}

/** RouteVO，路由对象 */
export interface RouteVO {
  /** 子路由列表 */
  children: RouteVO[];
  /** 组件路径 */
  component?: string;
  /** 路由属性 */
  meta?: Meta;
  /** 路由名称 */
  name?: string;
  /** 路由路径 */
  path?: string;
  /** 跳转链接 */
  redirect?: string;
}

/** Meta，路由属性 */
export interface Meta {
  /** 【目录】只有一个子路由是否始终显示 */
  alwaysShow?: boolean;
  /** 是否隐藏(true-是 false-否) */
  hidden?: boolean;
  /** ICON */
  icon?: string;
  /** 【菜单】是否开启页面缓存 */
  keepAlive?: boolean;
  /** 路由title */
  title?: string;
}
