import request from "@/utils/request";
import type { ConfigForm, ConfigPageQuery, ConfigPageVO } from "@/types/api/system/config";

const CONFIG_BASE_URL = "/api/app/config";

const ConfigAPI = {
  /** 获取配置分页数据 */
  getPage(queryParams?: ConfigPageQuery) {
    return request<any, PageResult<ConfigPageVO[]>>({
      url: `${CONFIG_BASE_URL}`,
      method: "get",
      params: queryParams,
    });
  },

  /** 获取配置表单数据 */
  getFormData(id: string) {
    return request<any, ConfigForm>({
      url: `${CONFIG_BASE_URL}/${id}`,
      method: "get",
    });
  },

  /** 新增配置 */
  create(data: ConfigForm) {
    return request({
      url: `${CONFIG_BASE_URL}`,
      method: "post",
      data,
    });
  },

  /** 更新配置 */
  update(id: string, data: ConfigForm) {
    return request({
      url: `${CONFIG_BASE_URL}/${id}`,
      method: "put",
      data,
    });
  },

  /** 批量删除配置，多个以英文逗号(,)分割 */
  deleteByIds(ids: string) {
    return request({
      url: `${CONFIG_BASE_URL}`,
      method: "delete",
      params: { ids },
    });
  },
};

export default ConfigAPI;
export type { ConfigForm, ConfigPageQuery, ConfigPageVO } from "@/types/api/system/config";
