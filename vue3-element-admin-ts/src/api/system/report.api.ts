import request from "@/utils/request";

const REPORT_BASE_URL = "/api/app/report-management";

const ReportAPI = {
  getList() {
    return request<any, ReportDefinitionVO[]>({
      url: REPORT_BASE_URL,
      method: "get",
    });
  },

  upsert(data: ReportDefinitionForm) {
    return request<any, ReportDefinitionVO>({
      url: `${REPORT_BASE_URL}/upsert`,
      method: "post",
      data,
    });
  },

  deleteByKey(key: string) {
    return request({
      url: REPORT_BASE_URL,
      method: "delete",
      params: { key },
    });
  },
};

export default ReportAPI;

export interface ReportDefinitionVO {
  id: string;
  key: string;
  name: string;
  description: string;
  isEnabled: boolean;
  lastModificationTime: string;
}

export interface ReportDefinitionForm {
  key: string;
  name: string;
  description: string;
  isEnabled: boolean;
}
