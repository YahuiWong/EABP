import request from "@/utils/request";

const AUDIT_LOG_BASE_URL = "/api/app/audit-logging";

const AuditLogAPI = {
  getList(params: AuditLogQuery) {
    return request<any, AuditLogPageResult>({
      url: AUDIT_LOG_BASE_URL,
      method: "get",
      params,
    });
  },

  record(data: CreateAuditLogForm) {
    return request({
      url: `${AUDIT_LOG_BASE_URL}/record`,
      method: "post",
      data,
    });
  },
};

export default AuditLogAPI;

export interface AuditLogQuery {
  eventType?: number;
  userName?: string;
  clientIp?: string;
  tenantId?: string;
  skipCount?: number;
  maxResultCount?: number;
}

export interface CreateAuditLogForm {
  eventType: number;
  severity: number;
  action: string;
  userName?: string;
  userId?: string;
  tenantId?: string;
  clientIp?: string;
  clientLocation?: string;
  userAgent?: string;
  requestMethod?: string;
  requestPath?: string;
  payload?: string;
  result?: string;
  isSuccess?: boolean;
  creationTime?: string;
}

export interface AuditLogItem {
  id: string;
  eventType: number;
  severity: number;
  action: string;
  userName?: string;
  userId?: string;
  tenantId?: string;
  clientIp?: string;
  clientLocation?: string;
  userAgent?: string;
  requestMethod?: string;
  requestPath?: string;
  payload?: string;
  result?: string;
  isSuccess: boolean;
  creationTime: string;
}

export interface AuditLogPageResult {
  totalCount: number;
  items: AuditLogItem[];
}
