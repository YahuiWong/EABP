import request from "@/utils/request";

const LANGUAGE_BASE_URL = "/api/app/language-management";

const LanguageAPI = {
  getList(resource: string, culture: string) {
    return request<any, LanguageTextVO[]>({
      url: LANGUAGE_BASE_URL,
      method: "get",
      params: { resource, culture },
    });
  },

  getValue(resource: string, culture: string, key: string) {
    return request<any, string>({
      url: `${LANGUAGE_BASE_URL}/value`,
      method: "get",
      params: { resource, culture, key },
    });
  },

  upsert(data: UpsertLanguageTextForm) {
    return request<any, LanguageTextVO>({
      url: `${LANGUAGE_BASE_URL}/upsert`,
      method: "post",
      data,
    });
  },

  delete(resource: string, culture: string, key: string) {
    return request({
      url: LANGUAGE_BASE_URL,
      method: "delete",
      params: { resource, culture, key },
    });
  },
};

export default LanguageAPI;

export interface LanguageTextVO {
  id: string;
  resource: string;
  culture: string;
  key: string;
  value: string;
  lastModificationTime: string;
}

export interface UpsertLanguageTextForm {
  resource: string;
  culture: string;
  key: string;
  value: string;
}
