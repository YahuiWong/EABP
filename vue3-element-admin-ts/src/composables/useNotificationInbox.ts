import NotificationAPI, {
  type UserNotificationQuery,
  type UserNotificationVO,
} from "@/api/system/notification.api";

type NotificationTimeCarrier = Pick<UserNotificationVO, "publishedTime" | "creationTime">;

function toTimestamp(value?: string) {
  if (!value) {
    return 0;
  }
  const normalized = value.includes("T") ? value : value.replace(" ", "T");
  const timestamp = Date.parse(normalized);
  return Number.isNaN(timestamp) ? 0 : timestamp;
}

export function resolveNotificationDisplayTime<T extends NotificationTimeCarrier>(notification: T) {
  return notification.publishedTime || notification.creationTime || "";
}

export function sortNotificationsByTime<T extends NotificationTimeCarrier>(
  notifications: readonly T[],
) {
  return [...notifications].sort((left, right) => {
    return (
      toTimestamp(resolveNotificationDisplayTime(right)) -
      toTimestamp(resolveNotificationDisplayTime(left))
    );
  });
}

export function countUnreadNotifications<T extends Pick<UserNotificationVO, "isRead">>(
  notifications: readonly T[],
) {
  return notifications.filter((item) => !item.isRead).length;
}

export function buildNotificationPreview<T extends UserNotificationVO>(
  notifications: readonly T[],
  limit = 5,
) {
  return sortNotificationsByTime(notifications).slice(0, limit);
}

export function useNotificationInbox(limit = 5) {
  const loading = ref(false);
  const notifications = ref<UserNotificationVO[]>([]);
  const detailDialogVisible = ref(false);
  const activeNotification = ref<UserNotificationVO | null>(null);

  const unreadCount = computed(() => countUnreadNotifications(notifications.value));
  const previewNotifications = computed(() => buildNotificationPreview(notifications.value, limit));

  let refreshPromise: Promise<void> | null = null;

  async function refresh(query: UserNotificationQuery = {}) {
    if (refreshPromise) {
      return refreshPromise;
    }

    refreshPromise = (async () => {
      loading.value = true;
      try {
        const list = await NotificationAPI.getMyList(query);
        notifications.value = sortNotificationsByTime(list);
      } finally {
        loading.value = false;
        refreshPromise = null;
      }
    })();

    return refreshPromise;
  }

  async function openNotification(id: string) {
    const detail = await NotificationAPI.getMyById(id);
    if (!detail) {
      activeNotification.value = null;
      detailDialogVisible.value = false;
      await refresh();
      return null;
    }

    activeNotification.value = detail.isRead ? detail : await NotificationAPI.markRead(id);
    detailDialogVisible.value = true;
    await refresh();
    return activeNotification.value;
  }

  async function markNotificationUnread(id: string) {
    await NotificationAPI.markUnread(id);
    await refresh();
  }

  function closeNotificationDialog() {
    detailDialogVisible.value = false;
    activeNotification.value = null;
  }

  return {
    loading,
    notifications,
    unreadCount,
    previewNotifications,
    detailDialogVisible,
    activeNotification,
    refresh,
    openNotification,
    markNotificationUnread,
    closeNotificationDialog,
  };
}
