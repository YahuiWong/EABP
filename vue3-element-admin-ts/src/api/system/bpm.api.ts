import request from "@/utils/request";

const BPM_BASE_URL = "/api/app/bpm-management";

const BpmAPI = {
  getList() {
    return request<any, BpmProcessVO[]>({
      url: BPM_BASE_URL,
      method: "get",
    });
  },

  upsert(data: BpmProcessForm) {
    return request<any, BpmProcessVO>({
      url: `${BPM_BASE_URL}/upsert`,
      method: "post",
      data,
    });
  },

  deleteByKey(key: string) {
    return request({
      url: BPM_BASE_URL,
      method: "delete",
      params: { key },
    });
  },
};

export default BpmAPI;

export interface BpmProcessVO {
  id: string;
  key: string;
  name: string;
  description: string;
  isEnabled: boolean;
  lastModificationTime: string;
}

export interface BpmProcessForm {
  key: string;
  name: string;
  description: string;
  isEnabled: boolean;
}
