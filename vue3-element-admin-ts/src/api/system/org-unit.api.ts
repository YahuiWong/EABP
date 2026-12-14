import request from "@/utils/request";

const ORG_UNIT_BASE_URL = "/api/app/organization-unit";

export interface OrganizationUnitQuery {
  /** 搜索关键字 */
  keywords?: string;
  /** 状态 */
  state?: boolean;
  organizationUnitName?: string;
  organizationUnitCode?: string;
}

export interface OrganizationUnitVO {
  id?: string;
  children?: OrganizationUnitVO[];
  creationTime: Date;
  creatorId: Guid | null;
  state: boolean;
  organizationUnitName: string;
  organizationUnitCode: string;
  leader?: string;
  parentId: string;
  remark?: string;
  orderNum: number;
}

export interface OrganizationUnitForm {
  id?: string;
  state: boolean;
  organizationUnitName: string;
  organizationUnitCode: string;
  leader?: string;
  parentId?: string;
  remark?: string;
  orderNum?: number;
}

export interface OrganizationUnitMemberQuery extends PageQuery {
  keyword?: string;
}

export interface OrganizationUnitMemberVO {
  id: string;
  userName: string;
  name?: string;
  nick?: string;
  phone?: number;
  state: boolean;
  organizationUnitId?: string | null;
  organizationUnitName?: string;
  creationTime: string;
}

export interface OrganizationUnitRoleQuery extends PageQuery {
  keyword?: string;
}

export interface OrganizationUnitRoleVO {
  id: string;
  roleName: string;
  roleCode: string;
  dataScope: number;
  state: boolean;
  orderNum: number;
  creationTime: string;
}

export interface OrganizationUnitRoleQuery extends PageQuery {
  keyword?: string;
}

export interface OrganizationUnitRoleVO {
  id: string;
  roleName: string;
  roleCode: string;
  dataScope: number;
  state: boolean;
  orderNum: number;
  creationTime: string;
}

const OrgUnitAPI = {
  getList(queryParams?: OrganizationUnitQuery) {
    return request<any, OrganizationUnitVO[]>({
      url: `${ORG_UNIT_BASE_URL}/list`,
      method: "get",
      params: queryParams,
    });
  },

  getOptions() {
    return request<any, OptionType[]>({
      url: `${ORG_UNIT_BASE_URL}/options`,
      method: "get",
    });
  },

  getFormData(id: string) {
    return request<any, OrganizationUnitForm>({
      url: `${ORG_UNIT_BASE_URL}/${id}`,
      method: "get",
    });
  },

  create(data: OrganizationUnitForm) {
    return request({
      url: `${ORG_UNIT_BASE_URL}`,
      method: "post",
      data,
    });
  },

  update(id: string, data: OrganizationUnitForm) {
    return request({
      url: `${ORG_UNIT_BASE_URL}/${id}`,
      method: "put",
      data,
    });
  },

  deleteByIds(ids: string) {
    return request({
      url: `${ORG_UNIT_BASE_URL}`,
      method: "delete",
      params: { ids },
    });
  },

  getMembers(orgUnitId: string, queryParams?: OrganizationUnitMemberQuery) {
    return request<any, PageResult<OrganizationUnitMemberVO>>({
      url: `${ORG_UNIT_BASE_URL}/${orgUnitId}/members`,
      method: "get",
      params: queryParams,
    });
  },

  assignMembers(orgUnitId: string, userIds: string[]) {
    return request({
      url: `${ORG_UNIT_BASE_URL}/${orgUnitId}/members:assign`,
      method: "post",
      data: { userIds },
    });
  },

  removeMembers(orgUnitId: string, userIds: string[]) {
    return request({
      url: `${ORG_UNIT_BASE_URL}/${orgUnitId}/members:remove`,
      method: "post",
      data: { userIds },
    });
  },

  getRoles(orgUnitId: string, queryParams?: OrganizationUnitRoleQuery) {
    return request<any, PageResult<OrganizationUnitRoleVO>>({
      url: `${ORG_UNIT_BASE_URL}/${orgUnitId}/roles`,
      method: "get",
      params: queryParams,
    });
  },

  assignRoles(orgUnitId: string, roleIds: string[]) {
    return request({
      url: `${ORG_UNIT_BASE_URL}/${orgUnitId}/roles:assign`,
      method: "post",
      data: { roleIds },
    });
  },

  removeRoles(orgUnitId: string, roleIds: string[]) {
    return request({
      url: `${ORG_UNIT_BASE_URL}/${orgUnitId}/roles:remove`,
      method: "post",
      data: { roleIds },
    });
  },
};

export default OrgUnitAPI;
