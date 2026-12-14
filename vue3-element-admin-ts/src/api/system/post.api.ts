import request from "@/utils/request";

const POST_BASE_URL = "/api/app/post";

const PostAPI = {
  /** 获取岗位分页数据 */
  getPage(queryParams?: PostPageQuery) {
    const params = queryParams
      ? {
          ...queryParams,
          postName: queryParams.postName ?? queryParams.keywords,
        }
      : queryParams;

    return request<any, PageResult<PostPageVO[]>>({
      url: `${POST_BASE_URL}`,
      method: "get",
      params,
    });
  },

  /**
   * 获取岗位表单数据
   *
   * @param id 岗位ID
   * @returns 岗位表单数据
   */
  getFormData(id: string) {
    return request<any, PostForm>({
      url: `${POST_BASE_URL}/${id}`,
      method: "get",
    });
  },

  /** 获取岗位下拉数据 */
  getOptions() {
    return request<any, OptionType[]>({
      url: `${POST_BASE_URL}/options`,
      method: "get",
    });
  },

  /** 新增岗位 */
  create(data: PostForm) {
    return request({
      url: `${POST_BASE_URL}`,
      method: "post",
      data,
    });
  },

  /**
   * 更新岗位
   *
   * @param id 岗位ID
   * @param data 岗位表单数据
   */
  update(id: string, data: PostForm) {
    return request({
      url: `${POST_BASE_URL}/${id}`,
      method: "put",
      data,
    });
  },

  /**
   * 批量删除岗位，多个以英文逗号(,)分割
   *
   * @param ids 岗位ID字符串，多个以英文逗号(,)分割
   */
  deleteByIds(ids: string) {
    return request({
      url: `${POST_BASE_URL}`,
      method: "delete",
      params: { ids },
    });
  },
};

export default PostAPI;

/** 岗位分页查询参数 */
export interface PostPageQuery extends PageQuery {
  /** 搜索关键字 */
  keywords?: string;
  /** 岗位名称 */
  postName?: string;
}

/** 岗位分页对象 */
export interface PostPageVO {
  creationTime?: Date;
  creatorId?: null;
  postName?: string;
  postCode?: string;
  remark?: string;
  dataScope?: number;
  state?: boolean;
  orderNum?: number;
  id?: string;
}

/** 岗位表单对象 */
export interface PostForm {
  creationTime?: Date;
  creatorId?: null;
  postName?: string;
  postCode?: string;
  remark?: string;
  dataScope?: number;
  state?: boolean;
  orderNum?: number;
  id?: string;
  deptIds: Array<string>;
  menuIds: Array<string>;
}
