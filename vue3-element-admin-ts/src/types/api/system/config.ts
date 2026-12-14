/** 配置分页查询参数 */
export interface ConfigPageQuery extends PageQuery {
  /** 搜索关键字 */
  keywords?: string;
}

/** 配置分页对象 */
export interface ConfigPageVO {
  id: string;
  configName: string;
  configKey: string;
  configValue: string;
  configType: string;
  orderNum: number;
  remark: string;
  creationTime: Date;
}

/** 配置表单对象 */
export interface ConfigForm {
  id?: string;
  configName?: string;
  configKey?: string;
  configValue?: string;
  configType?: string;
  orderNum?: number;
  remark?: string;
  creationTime?: Date;
}
