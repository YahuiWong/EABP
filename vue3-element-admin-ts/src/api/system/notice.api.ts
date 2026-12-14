import request from "@/utils/request";

const NOTICE_BASE_URL = "/api/app/notice";

const NoticeAPI = {
  /** 获取公告分页数据 */
  getPage(queryParams?: NoticePageQuery) {
    const params = queryParams
      ? {
          ...queryParams,
          // Backward-compatible field: legacy page used `keywords`.
          title: queryParams.title ?? queryParams.keywords,
        }
      : queryParams;

    return request<any, PageResult<NoticePageVO[]>>({
      url: `${NOTICE_BASE_URL}`,
      method: "get",
      params,
    });
  },

  /** 我的通知分页（兼容旧页面调用） */
  getMyNoticePage(queryParams?: NoticePageQuery) {
    return this.getPage(queryParams);
  },

  /**
   * 获取公告表单数据
   *
   * @param id 公告ID
   * @returns 公告表单数据
   */
  getFormData(id: string) {
    return request<any, NoticeForm>({
      url: `${NOTICE_BASE_URL}/${id}`,
      method: "get",
    });
  },

  /** 新增公告 */
  create(data: NoticeForm) {
    return request({
      url: `${NOTICE_BASE_URL}`,
      method: "post",
      data,
    });
  },

  /**
   * 更新公告
   *
   * @param id 公告ID
   * @param data 公告表单数据
   */
  update(id: string, data: NoticeForm) {
    return request({
      url: `${NOTICE_BASE_URL}/${id}`,
      method: "put",
      data,
    });
  },

  /**
   * 批量删除公告，多个以英文逗号(,)分割
   *
   * @param ids 公告ID字符串，多个以英文逗号(,)分割
   */
  deleteByIds(ids: string) {
    return request({
      url: `${NOTICE_BASE_URL}`,
      method: "delete",
      params: { ids },
    });
  },
};

export default NoticeAPI;

/** 公告分页查询参数 */
export interface NoticePageQuery extends PageQuery {
  /** 搜索关键字 */
  keywords?: string;
  title?: string;
}

/** 公告分页对象 */
export interface NoticePageVO {
  id: string;
  title: string;
  type: string;
  content: string;
  isDeleted: boolean;
  creationTime: Date;
  creatorId: string;
  lastModifierId: string;
  lastModificationTime: Date;
  orderNum: number;
  state: boolean;
}

/** 公告表单对象 */
export interface NoticeForm {
  id?: string;
  title?: string;
  type?: string;
  content?: string;
  isDeleted?: boolean;
  creationTime?: Date;
  creatorId?: string;
  lastModifierId?: string;
  lastModificationTime?: Date;
  orderNum?: number;
  state?: boolean;
}
