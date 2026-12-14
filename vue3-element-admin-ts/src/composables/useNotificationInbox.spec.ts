import { describe, expect, it, vi } from "vitest";

vi.mock("@/api/system/notification.api", () => ({
  default: {},
}));
import {
  buildNotificationPreview,
  countUnreadNotifications,
  resolveNotificationDisplayTime,
  sortNotificationsByTime,
} from "./useNotificationInbox";

const notifications = [
  {
    id: "n-1",
    title: "earlier",
    content: "content-1",
    type: "System",
    isPublished: true,
    targetScope: "All" as const,
    targetUserIds: [],
    targetRoleNames: [],
    isRead: true,
    publishedTime: "2026-04-21 09:00:00",
    creationTime: "2026-04-21 08:00:00",
    lastModificationTime: "2026-04-21 09:00:00",
  },
  {
    id: "n-2",
    title: "later",
    content: "content-2",
    type: "System",
    isPublished: true,
    targetScope: "All" as const,
    targetUserIds: [],
    targetRoleNames: [],
    isRead: false,
    publishedTime: "2026-04-21 10:00:00",
    creationTime: "2026-04-21 08:30:00",
    lastModificationTime: "2026-04-21 10:00:00",
  },
  {
    id: "n-3",
    title: "draft-like",
    content: "content-3",
    type: "System",
    isPublished: false,
    targetScope: "All" as const,
    targetUserIds: [],
    targetRoleNames: [],
    isRead: false,
    publishedTime: undefined,
    creationTime: "2026-04-21 07:30:00",
    lastModificationTime: "2026-04-21 07:30:00",
  },
];

describe("useNotificationInbox helpers", () => {
  it("resolveNotificationDisplayTime should prefer publishedTime", () => {
    expect(resolveNotificationDisplayTime(notifications[0])).toBe("2026-04-21 09:00:00");
    expect(resolveNotificationDisplayTime(notifications[2])).toBe("2026-04-21 07:30:00");
  });

  it("sortNotificationsByTime should order latest first", () => {
    expect(sortNotificationsByTime(notifications).map((item) => item.id)).toEqual([
      "n-2",
      "n-1",
      "n-3",
    ]);
  });

  it("countUnreadNotifications should count unread items", () => {
    expect(countUnreadNotifications(notifications)).toBe(2);
  });

  it("buildNotificationPreview should return latest limited items", () => {
    expect(buildNotificationPreview(notifications, 2).map((item) => item.id)).toEqual([
      "n-2",
      "n-1",
    ]);
  });
});
