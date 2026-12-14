import request from "@/utils/request";

const NOTIFICATION_BASE_URL = "/api/app/notification-management";

const NotificationAPI = {
  getList(params?: NotificationQuery) {
    return request<any, NotificationVO[]>({
      url: NOTIFICATION_BASE_URL,
      method: "get",
      params,
    });
  },

  getById(id: string) {
    return request<any, NotificationVO | null>({
      url: `${NOTIFICATION_BASE_URL}/${id}`,
      method: "get",
    });
  },

  upsert(data: NotificationForm) {
    return request<any, NotificationVO>({
      url: `${NOTIFICATION_BASE_URL}/upsert`,
      method: "post",
      data,
    });
  },

  publish(id: string, isPublished = true) {
    return request<any, NotificationVO>({
      url: `${NOTIFICATION_BASE_URL}/${id}/publish`,
      method: "post",
      params: { isPublished },
    });
  },

  batchPublish(data: NotificationBatchPublishForm) {
    return request<any, NotificationVO[]>({
      url: `${NOTIFICATION_BASE_URL}/batch-publish`,
      method: "post",
      data,
    });
  },

  deleteById(id: string) {
    return request({
      url: `${NOTIFICATION_BASE_URL}/${id}`,
      method: "delete",
    });
  },

  getMyList(params?: UserNotificationQuery) {
    return request<any, UserNotificationVO[]>({
      url: `${NOTIFICATION_BASE_URL}/my-list`,
      method: "get",
      params,
    });
  },

  getMyById(id: string) {
    return request<any, UserNotificationVO | null>({
      url: `${NOTIFICATION_BASE_URL}/${id}/my`,
      method: "get",
    });
  },

  markRead(id: string) {
    return request<any, UserNotificationVO>({
      url: `${NOTIFICATION_BASE_URL}/${id}/read`,
      method: "post",
    });
  },

  markUnread(id: string) {
    return request<any, UserNotificationVO>({
      url: `${NOTIFICATION_BASE_URL}/${id}/unread`,
      method: "post",
    });
  },
};

export default NotificationAPI;

export type NotificationTargetScope = "All" | "Tenant" | "Users" | "Roles";

export interface NotificationVO {
  id: string;
  title: string;
  content: string;
  type: string;
  isPublished: boolean;
  targetScope: NotificationTargetScope;
  targetUserIds: string[];
  targetRoleNames: string[];
  tenantId?: string;
  publishedTime?: string;
  creationTime: string;
  lastModificationTime: string;
}

export interface UserNotificationVO extends NotificationVO {
  isRead: boolean;
  readTime?: string;
}

export interface NotificationForm {
  id?: string;
  title: string;
  content: string;
  type: string;
  isPublished: boolean;
  targetScope: NotificationTargetScope;
  targetUserIds: string[];
  targetRoleNames: string[];
  tenantId?: string;
}

export interface NotificationBatchPublishForm {
  ids: string[];
  isPublished: boolean;
}

export interface NotificationQuery {
  keyword?: string;
  isPublished?: boolean;
  tenantId?: string;
  targetScope?: NotificationTargetScope;
}

export interface UserNotificationQuery {
  keyword?: string;
  isRead?: boolean;
}
