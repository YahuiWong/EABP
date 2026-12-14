import { beforeEach, describe, expect, it, vi } from "vitest";
import NotificationAPI from "./notification.api";
import request from "@/utils/request";

vi.mock("@/utils/request", () => ({
  default: vi.fn(),
}));

const mockedRequest = vi.mocked(request);

describe("notification api", () => {
  beforeEach(() => {
    mockedRequest.mockClear();
  });

  it("should call list and publish endpoints", () => {
    NotificationAPI.getList({ keyword: "upgrade", isPublished: true });
    NotificationAPI.publish("id-1", false);

    expect(mockedRequest).toHaveBeenNthCalledWith(1, {
      url: "/api/app/notification-management",
      method: "get",
      params: { keyword: "upgrade", isPublished: true },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(2, {
      url: "/api/app/notification-management/id-1/publish",
      method: "post",
      params: { isPublished: false },
    });
  });

  it("should call user inbox endpoints", () => {
    NotificationAPI.getMyList({ keyword: "urgent", isRead: false });
    NotificationAPI.getMyById("id-2");
    NotificationAPI.markRead("id-2");
    NotificationAPI.markUnread("id-2");

    expect(mockedRequest).toHaveBeenNthCalledWith(1, {
      url: "/api/app/notification-management/my-list",
      method: "get",
      params: { keyword: "urgent", isRead: false },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(2, {
      url: "/api/app/notification-management/id-2/my",
      method: "get",
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(3, {
      url: "/api/app/notification-management/id-2/read",
      method: "post",
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(4, {
      url: "/api/app/notification-management/id-2/unread",
      method: "post",
    });
  });
});
