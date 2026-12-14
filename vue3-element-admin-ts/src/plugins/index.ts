import type { App } from "vue";

import { setupDirective } from "@/directive";
import { setupI18n } from "@/lang";
import { setupRouter } from "@/router";
import { setupStore } from "@/store";
import { setupElIcons } from "./icons";
import { setupPermission } from "./permission";
import { InstallCodeMirror } from "codemirror-editor-vue3";
import router from "@/router";
import { useUserStoreHook } from "@/store/modules/user.store";
import realtimeManager from "@/utils/realtime-manager";
import { getAccessToken } from "@/utils/auth";

export default {
  install(app: App<Element>) {
    // 自定义指令(directive)
    setupDirective(app);
    // 路由(router)
    setupRouter(app);
    // 状态管理(store)
    setupStore(app);
    // 国际化
    setupI18n(app);
    // Element-plus图标
    setupElIcons(app);
    // 路由守卫
    setupPermission();
    // 初始化 Realtime WebSocket（登录后自动保持连接）
    realtimeManager.on("ReceiveNotice", (message) => {
      const payload = (message.payload ?? {}) as { title?: string; content?: string };
      ElNotification({
        title: payload.title || "系统通知",
        message: payload.content || "收到新通知",
        type: "info",
      });
    });
    realtimeManager.on("forceOut", async (message) => {
      console.log('[Realtime] forceOut event received:', message);
      ElMessage.warning(String(message.payload || "你已被强制退出"));
      await useUserStoreHook().clearSessionAndCache();
      router.push("/login");
    });
    router.beforeEach((_to, _from, next) => {
      if (getAccessToken()) {
        realtimeManager.start();
      } else {
        realtimeManager.stop();
      }
      next();
    });
    if (getAccessToken()) {
      realtimeManager.start();
    }
    // 注册 CodeMirror
    app.use(InstallCodeMirror);
  },
};
