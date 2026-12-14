import request from "@/utils/request";

const DICT_BASE_URL = "/api/app/dictionary-type";
const DICT_ITEM_BASE_URL = "/api/app/dictionary";

const DictAPI = {
  //---------------------------------------------------
  // 字典相关接口
  //---------------------------------------------------

  /**
   * 字典分页列表
   *
   * @param queryParams 查询参数
   * @returns 字典分页结果
   */
  getPage(queryParams: DictPageQuery) {
    return request<any, PageResult<DictPageVO[]>>({
      url: `${DICT_BASE_URL}`,
      method: "get",
      params: queryParams,
    });
  },

  /**
   * 字典列表
   *
   * @returns 字典列表
   */
  getList() {
    return request<any, OptionType[]>({
      url: `${DICT_BASE_URL}`,
      method: "get",
    });
  },

  /**
   * 字典表单数据
   *
   * @param id 字典ID
   * @returns 字典表单数据
   */
  getFormData(id: string) {
    return request<any, DictForm>({
      url: `${DICT_BASE_URL}/${id}`,
      method: "get",
    });
  },

  /**
   * 新增字典
   *
   * @param data 字典表单数据
   */
  create(data: DictForm) {
    return request({
      url: `${DICT_BASE_URL}`,
      method: "post",
      data,
    });
  },

  /**
   * 修改字典
   *
   * @param id 字典ID
   * @param data 字典表单数据
   */
  update(id: string, data: DictForm) {
    return request({
      url: `${DICT_BASE_URL}/${id}`,
      method: "put",
      data,
    });
  },

  /**
   * 删除字典
   *
   * @param ids 字典ID，多个以英文逗号(,)分隔
   */
  deleteByIds(ids: string) {
    return request({
      url: `${DICT_BASE_URL}`,
      method: "delete",
      params: { ids },
    });
  },

  //---------------------------------------------------
  // 字典项相关接口
  //---------------------------------------------------
  /**
   * 获取字典分页列表
   *
   * @param queryParams 查询参数
   * @returns 字典分页结果
   */
  getDictItemPage(dictCode: string, queryParams: DictItemPageQuery) {
    return request<any, PageResult<DictItemPageVO[]>>({
      url: `${DICT_ITEM_BASE_URL}`,
      method: "get",
      params: {
        ...queryParams,
        dictType: queryParams.dictType || dictCode,
      },
    });
  },

  /**
   * 获取字典项列表
   */
  getDictItems(dictCode: string) {
    return request<any, DictItemOption[]>({
      url: `${DICT_ITEM_BASE_URL}/options/${dictCode}`,
      method: "get",
    });
  },

  /**
   * 新增字典项
   */
  createDictItem(dictCode: string, data: DictItemForm) {
    return request({
      url: `${DICT_ITEM_BASE_URL}`,
      method: "post",
      data: {
        ...data,
        dictType: data.dictType || dictCode,
      },
    });
  },

  /**
   * 获取字典项表单数据
   *
   * @param id 字典项ID
   * @returns 字典项表单数据
   */
  getDictItemFormData(dictCode: string, id: string) {
    return request<any, ResponseData<DictItemForm>>({
      url: `${DICT_ITEM_BASE_URL}/${id}`,
      method: "get",
    });
  },

  /**
   * 修改字典项
   */
  updateDictItem(dictCode: string, id: string, data: DictItemForm) {
    return request({
      url: `${DICT_ITEM_BASE_URL}/${id}`,
      method: "put",
      data: {
        ...data,
        dictType: data.dictType || dictCode,
      },
    });
  },

  /**
   * 删除字典项
   */
  deleteDictItems(ids: string) {
     return request({
      url: `${DICT_ITEM_BASE_URL}`,
      method: "delete",
      params: { ids },
    });
  },
};

export default DictAPI;

/**
 * 字典查询参数
 */
export interface DictPageQuery extends PageQuery {
  /**
   * 关键字(字典名称/编码)
   */
  dictName?: string;

  dictType?: string;
  /**
   * 字典状态（1:启用，0:禁用）
   */
  state?: boolean;
}

/**
 * 字典分页对象
 */
export interface DictPageVO {
    id:           string;
    creationTime: Date;
    creatorId:    string;
    dictName:     string;
    dictType:     string;
    remark:       string;
    state:        boolean;
}

/**
 * 字典
 */
export interface DictForm {
    id?:           string;
    creationTime?: Date;
    creatorId:    string;
    dictName:     string;
    dictType:     string;
    remark:       string;
    state:        boolean;
}

/**
 * 字典查询参数
 */
export interface DictItemPageQuery extends PageQuery {
    dictType:     string;
    dictLabel:    string;
    dictValue:    string;
    state?:        boolean;
}

/**
 * 字典分页对象
 */
export interface DictItemPageVO {
    id:           string;
    orderNum:     number;
    creationTime: Date;
    creatorId:    string;
    remark:       string;
    listClass:    string;
    cssClass:     string;
    dictType:     string;
    dictLabel:    string;
    dictValue:    string;
    isDefault:    boolean;
    state:        boolean;
}

/**
 * 字典
 */
export interface DictItemForm {
    id?:           string;
    orderNum:  number;
    remark:    string;
    listClass: string;
    cssClass:  string;
    dictType:  string;
    dictLabel: string;
    dictValue: string;
    isDefault: boolean;
    state:     boolean;
}

/**
 * 字典项下拉选项
 */
export interface DictItemOption {
  /** 字典数据值 */
  value: string;

  /** 字典数据标签 */
  label: string;

  /** 标签类型 */
  tagType: string;
}
