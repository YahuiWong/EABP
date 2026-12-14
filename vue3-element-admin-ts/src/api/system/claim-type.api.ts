import request from "@/utils/request";

const CLAIM_TYPE_BASE_URL = "/api/app/claim-type";

const ClaimTypeAPI = {
  getPage(queryParams: ClaimTypePageQuery) {
    return request<any, PageResult<ClaimTypePageVO[]>>({
      url: CLAIM_TYPE_BASE_URL,
      method: "get",
      params: queryParams,
    });
  },

  getFormData(id: string) {
    return request<any, ClaimTypeForm>({
      url: `${CLAIM_TYPE_BASE_URL}/${id}`,
      method: "get",
    });
  },

  create(data: ClaimTypeForm) {
    return request({
      url: CLAIM_TYPE_BASE_URL,
      method: "post",
      data,
    });
  },

  update(id: string, data: ClaimTypeForm) {
    return request({
      url: `${CLAIM_TYPE_BASE_URL}/${id}`,
      method: "put",
      data,
    });
  },

  deleteByIds(ids: string) {
    return request({
      url: CLAIM_TYPE_BASE_URL,
      method: "delete",
      params: { ids },
    });
  },
};

export default ClaimTypeAPI;

export interface ClaimTypePageQuery extends PageQuery {
  keyword?: string;
  state?: boolean;
}

export interface ClaimTypePageVO {
  id?: string;
  claimType: string;
  displayName: string;
  description?: string;
  isRequired: boolean;
  state: boolean;
  orderNum: number;
}

export interface ClaimTypeForm {
  id?: string;
  claimType: string;
  displayName: string;
  description?: string;
  isRequired: boolean;
  state: boolean;
  orderNum: number;
}
