import request from "@/utils/request";

const GDPR_BASE_URL = "/api/gdpr";

/**
 * GDPR management API client.
 * Covers consent tracking, data subject requests (Art.15/Art.17), and retention policies.
 */
const GdprAPI = {
  /** Record a new user consent (posted by backend using CurrentUserId). */
  recordConsent(data: { purpose: string; consentVersion: number; ipAddress?: string }) {
    return request<any, void>({ url: `${GDPR_BASE_URL}/consent`, method: "post", data });
  },

  /** Query all consents for a given user. */
  getConsents(userId: string) {
    return request<any, ConsentVO[]>({
      url: `${GDPR_BASE_URL}/consents`,
      method: "get",
      params: { userId },
    });
  },

  /** Submit a data subject request (Export or Erasure). */
  submitDataRequest(data: { requestType: string }) {
    return request<any, DataRequestVO>({
      url: `${GDPR_BASE_URL}/requests`,
      method: "post",
      data,
    });
  },

  /** Get the status of a specific data request. */
  getDataRequestStatus(requestId: string) {
    return request<any, DataRequestVO>({
      url: `${GDPR_BASE_URL}/requests/${requestId}`,
      method: "get",
    });
  },

  /** Get download info for a completed export request. */
  getExportDownloadInfo(requestId: string) {
    return request<any, ExportDownloadVO>({
      url: `${GDPR_BASE_URL}/requests/${requestId}/download-info`,
      method: "get",
    });
  },

  /** Download the exported file bytes. */
  downloadExport(requestId: string) {
    return request<BlobPart, Blob>({
      url: `${GDPR_BASE_URL}/requests/${requestId}/download`,
      method: "get",
      responseType: "blob",
    });
  },

  /** List all retention policies. */
  getRetentionPolicies() {
    return request<any, RetentionPolicyVO[]>({
      url: `${GDPR_BASE_URL}/retention-policies`,
      method: "get",
    });
  },

  /** Create or update a retention policy. */
  configureRetentionPolicy(data: { categoryName: string; retentionDays: number; actionOnExpiry?: string }) {
    return request<any, void>({
      url: `${GDPR_BASE_URL}/retention-policies`,
      method: "post",
      data,
    });
  },
};

export default GdprAPI;

// ============================================================================
// TypeScript interfaces (mirror C# DTOs)
// ============================================================================

/** ConsentDto — inherits EntityDto<Guid> => has `id: string`. */
export interface ConsentVO {
  id: string;
  userId: string;
  purpose: "TermsOfService" | "PrivacyPolicy" | "Marketing";
  consentVersion: number;
  ipAddress?: string;
  consentTime: string;
  expirationTime?: string;
}

/** DataRequestDto — inherits EntityDto<Guid> => has `id: string`. */
export interface DataRequestVO {
  id: string;
  userId: string;
  requestType: "Export" | "Erasure";
  status: "Pending" | "Processing" | "Completed" | "Failed";
  requestedTime: string;
  completedTime?: string;
  errorDetail?: string;
}

/** GdprExportDownloadDto. */
export interface ExportDownloadVO {
  requestId: string;
  storageKey: string;
  fileName: string;
  contentType: string;
}

/** RetentionPolicyDto — inherits EntityDto<Guid> => has `id: string`. */
export interface RetentionPolicyVO {
  id: string;
  categoryName: string;
  retentionDays: number;
  actionOnExpiry: string;
  isActive: boolean;
}
