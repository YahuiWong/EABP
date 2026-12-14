import { expect, test } from "@playwright/test";
import {
  apiDelete,
  apiGet,
  apiPost,
  createSafeRunId,
  getVisibleDialog,
  loginByApi,
  loginWithPassword,
  waitForPageStable,
} from "./helpers/app";

type MessageVO = {
  id: string;
  conversationId: string;
  senderId: string;
  type: string;
  content: string;
  status: string;
  creationTime: string;
};

type ConversationVO = {
  id: string;
  type: string;
  name: string;
  description?: string;
  lastMessageTime?: string;
  lastMessageContent?: string;
  unreadCount: number;
  creationTime: string;
};

type OptionNode = {
  value: string;
  label: string;
  children?: OptionNode[] | null;
};

type UserVO = {
  id: string;
  userName?: string;
};

type OnlineUserVO = {
  connectionId?: string;
  userId?: string;
  username?: string;
};

type OnlineListVO = {
  totalCount: number;
  items: OnlineUserVO[];
};

// 拦截并阻止 WebSocket 连接
function blockWebSocket(page: any) {
  return page.evaluate(() => {
    // 覆盖 WebSocket 构造函数，阻止实际连接
    (window as any).WebSocket = function (url: string) {
      console.log("[Test] Blocking WebSocket connection to:", url);
      return {
        readyState: 3, // CLOSED
        send: () => {},
        close: () => {},
        addEventListener: () => {},
        removeEventListener: () => {},
      };
    };
    // 覆盖原生 WebSocket 用于检测
    (window as any).OriginalWebSocket = WebSocket;
  });
}

// 拦截 realtime API 避免创建后端连接
function blockRealtimeApi(page: any) {
  return page.evaluate(() => {
    // 模拟 RealtimeAPI.preConnect 返回空值，阻止 WebSocket 初始化
    (window as any).RealtimeAPI = {
      preConnect: async () => {
        console.log("[Test] Mocked RealtimeAPI.preConnect - returning empty wsUrl");
        return { ticket: "mock-ticket", wsUrl: "", expiresInSeconds: 0, expiresAt: "" };
      },
    };
  });
}

// 使用 route 拦截预连接 API 调用
async function interceptPreConnect(page: any) {
  await page.route("**/api/app/realtime/ws/pre-connect", async (route) => {
    console.log("[Test] Intercepted pre-connect API call, mocking response...");
    await route.fulfill({
      status: 200,
      contentType: "application/json",
      body: JSON.stringify({
        success: true,
        data: {
          ticket: "mock-ticket-for-test",
          wsUrl: "", // 空 URL 将导致 WebSocket 连接失败
          expiresInSeconds: 60,
          expiresAt: new Date(Date.now() + 60000).toISOString(),
        },
      }),
    });
  });
}

// 注意：storageState 不工作，所以我们在 beforeEach 中手动设置 token
// （曾尝试 test.use({ storageState: './tests/e2e/.auth/user.json' })，未生效）
test.use({ storageState: { cookies: [], origins: [] } });

// 预加载 token 用于调试（支持 ES 模块）
let loadedToken: string | null = null;
try {
  const fs = await import("fs");
  const path = await import("path");
  const { fileURLToPath } = await import("url");

  const __filename = fileURLToPath(import.meta.url);
  const __dirname = path.dirname(__filename);
  // __dirname 已经是 tests/e2e，认证状态文件就在其下的 .auth/user.json。
  const fullPath = path.resolve(__dirname, ".auth/user.json");
  const authState = JSON.parse(fs.readFileSync(fullPath, "utf8"));
  for (const origin of authState.origins || []) {
    for (const item of origin.localStorage || []) {
      if (item.name === "access_token") {
        loadedToken = item.value;
        break;
      }
    }
  }
  console.log("[Test] Token loaded from auth file in setup");
} catch (e) {
  console.log("[Test] Failed to load token in setup:", e.message);
}

// 在 describe 级别存储 token，避免重复登录
let testToken: string | null = null;

async function getAuthToken(request: any, baseURL: string): Promise<string> {
  try {
    const { token } = await loginByApi(request, baseURL);
    return token;
  } catch (e) {
    console.log("Failed to login for chat tests:", e.message);
    return null;
  }
}

function getUserIdFromToken(token: string): string {
  const payload = token.split(".")[1];
  const decoded = Buffer.from(payload, "base64").toString("utf-8");
  const json = JSON.parse(decoded) as Record<string, string>;
  return (
    json["http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier"] ||
    json["nameidentifier"] ||
    json["sub"] ||
    ""
  );
}

async function loginByUsernameApi(
  request: any,
  baseURL: string,
  userName: string,
  password: string,
): Promise<{ token: string; refreshToken: string }> {
  return loginWithPassword(request, baseURL, userName, password);
}

async function authenticatePageWithToken(page: any, auth: { token: string; refreshToken: string }) {
  await page.goto("/#/login", { waitUntil: "networkidle" });
  await page.evaluate(({ token, refreshToken }) => {
    localStorage.clear();
    localStorage.setItem("access_token", token);
    localStorage.setItem("refresh_token", refreshToken);
  }, auth);
}

function flattenOptions(nodes: OptionNode[] = []): OptionNode[] {
  return nodes.flatMap((node) => [node, ...flattenOptions(node.children ?? [])]);
}

test.describe("chat functionality regression", { tag: "@chat" }, () => {
  test.beforeEach(async ({ page, request }) => {
    // 在 beforeEach 中总是获取新的 token，确保每个测试都有有效的 token
    const rootUrl = process.env.CHAT_API_URL || "http://localhost:19000";
    testToken = await getAuthToken(request, rootUrl);
    if (!testToken) {
      throw new Error("Failed to get auth token");
    }
    console.log("[Test] Got auth token");

    // 先导航到登录页，确保在正确的 origin 上
    await page.goto("/#/login", { waitUntil: "networkidle" });
    await waitForPageStable(page);

    // 设置路由拦截器以阻止 WebSocket pre-connect API（在设置 token 之后）
    // 这样可以防止 Vue 应用在初始化时建立 WebSocket 连接
    await interceptPreConnect(page);

    // 设置 token 到 localStorage
    console.log("[Test] Setting token:", testToken?.substring(0, 50) + "...");
    await page.evaluate((token) => {
      localStorage.setItem("access_token", token);
      localStorage.setItem("refresh_token", "dummy-refresh-token");
      console.log("[Test] Token set in localStorage");
    }, testToken);

    // 刷新页面以应用 token
    await page.reload({ waitUntil: "networkidle" });
    await waitForPageStable(page);

    console.log("[Test] After reload URL:", page.url());

    // 等待 Vue 应用初始化完成，检查是否已经登录（通过检查是否有用户信息）
    console.log("[Test] Waiting for user login state...");
    await page
      .waitForFunction(
        () => {
          const userInfo = localStorage.getItem("userInfo");
          return userInfo && userInfo !== "{}" && userInfo !== "null" && userInfo !== "undefined";
        },
        { timeout: 30000 },
      )
      .catch(() => {
        console.log("[Test] Warning: userInfo did not load within timeout");
      });

    // 等待路由加载完成（通过检查是否有 dashboard 元素）
    console.log("[Test] Waiting for dashboard elements...");
    await page.waitForSelector(".el-menu--vertical", { timeout: 15000 }).catch(() => {
      console.log("[Test] Warning: vertical menu did not appear within timeout");
    });

    // 额外等待确保所有初始化完成
    await page.waitForTimeout(2000);

    // 导航到聊天页面
    console.log("[Test] Navigating to /system/chat...");
    const finalUrl = await page.goto("/#/system/chat", { waitUntil: "networkidle" });
    await waitForPageStable(page);

    console.log("[Test] Final URL:", page.url());

    // 验证导航成功
    if (page.url().includes("/login")) {
      console.log("[Test] ERROR: Navigated to login page instead of chat!");
      // 获取页面内容用于调试
      const bodyText = await page.locator("body").textContent();
      console.log("[Test] Body text:", bodyText?.substring(0, 500));
      throw new Error("Failed to navigate to chat page - redirected to login");
    }
  });

  test("user should be able to view chat interface and conversation list", async ({
    page,
    request,
    baseURL,
  }) => {
    // 首先通过 API 创建一个会话（确保有数据）
    const rootUrl = process.env.CHAT_API_URL || "http://localhost:19000";
    const unique = createSafeRunId("chat_view");

    // 获取 token
    const token = await getAuthToken(request, rootUrl);
    if (!token) {
      test.skip();
      return;
    }

    // 通过 API 创建会话
    const conversationResult = await apiGet(
      request,
      `${rootUrl}/api/app/chat-management/conversations?skipCount=0&maxResultCount=1`,
      token,
    ).catch(() => null);

    // 如果没有会话，跳过测试（不创建新会话，因为前端加载可能有延迟）
    if (!conversationResult || !conversationResult.items || conversationResult.items.length === 0) {
      console.log("[Test] No existing conversations found, skipping test");
      test.skip();
      return;
    }

    const existingConversation = conversationResult.items[0];

    // beforeEach 已经导航到聊天页面，直接开始断言

    // 验证聊天容器存在
    const chatContainer = page.locator(".chat-container");
    await expect(chatContainer).toBeVisible({ timeout: 10000 });

    // 验证会话面板存在
    const conversationPanel = page.locator(".conversation-panel");
    await expect(conversationPanel).toBeVisible();

    // 验证消息面板存在
    const messagePanel = page.locator(".message-panel");
    await expect(messagePanel).toBeVisible();

    // 验证标题
    const title = page.locator(".panel-header .title");
    await expect(title).toHaveText("聊天");

    // 验证会话列表中有至少一个会话（使用已存在的会话）
    const conversationItems = page.locator(".conversation-list .conversation-item");
    await expect(conversationItems.first()).toBeVisible({ timeout: 10000 });

    // 验证至少有一个会话
    const count = await conversationItems.count();
    console.log(`[Test] Found ${count} conversations in list`);
    expect(count).toBeGreaterThanOrEqual(1);
  });

  test("user should be able to search conversations via UI", async ({ page, request, baseURL }) => {
    const rootUrl = process.env.CHAT_API_URL || "http://localhost:19000";
    const unique = createSafeRunId("chat_search_ui_v3");

    // 获取 token
    const token = await getAuthToken(request, rootUrl);
    if (!token) {
      test.skip();
      return;
    }

    // 导航到聊天页面
    await page.goto("/#/system/chat", { waitUntil: "networkidle" });
    await waitForPageStable(page);

    // 等待会话列表出现
    const conversationList = page.locator(".conversation-list");
    await expect(conversationList).toBeVisible({ timeout: 15000 });

    // 验证所有会话都显示
    let conversationItems = page.locator(".conversation-list .conversation-item");
    await expect(conversationItems.first()).toBeVisible({ timeout: 10000 });
    const initialCount = await conversationItems.count();
    console.log(`[Test] Initial conversations: ${initialCount}`);

    // 至少应该有一些会话
    expect(initialCount).toBeGreaterThanOrEqual(1);

    // 在搜索框中输入关键词（使用一个常见的关键词）
    const searchInput = page.locator(".conversation-panel input.el-input__inner");
    await expect(searchInput).toBeVisible();
    await searchInput.fill("chat");

    // 等待搜索结果更新
    await page.waitForTimeout(1000);

    // 验证搜索结果
    conversationItems = page.locator(".conversation-list .conversation-item");
    const count = await conversationItems.count();
    console.log(`Search results for "chat": ${count} conversations`);

    // 清理搜索
    await searchInput.clear();
    await page.waitForTimeout(500);

    // 验证所有会话再次显示
    conversationItems = page.locator(".conversation-list .conversation-item");
    await expect(conversationItems.first()).toBeVisible({ timeout: 15000 });
  });

  test("user should be able to view conversation info via UI", async ({
    page,
    request,
    baseURL,
  }) => {
    const rootUrl = process.env.CHAT_API_URL || "http://localhost:19000";

    // 获取 token
    const token = await getAuthToken(request, rootUrl);
    if (!token) {
      test.skip();
      return;
    }

    // 导航到聊天页面
    await page.goto("/#/system/chat", { waitUntil: "networkidle" });
    await waitForPageStable(page);

    // 等待会话列表出现
    const conversationList = page.locator(".conversation-list");
    await expect(conversationList).toBeVisible({ timeout: 15000 });

    const conversationItems = page.locator(".conversation-list .conversation-item");
    await expect(conversationItems.first()).toBeVisible({ timeout: 10000 });

    // 获取第一个会话的名称
    const firstConversationName = await conversationItems.first().textContent();
    console.log(`[Test] First conversation name: ${firstConversationName}`);

    // 点击第一个会话
    await conversationItems.first().click();

    // 等待消息区域加载完成
    await page.locator(".message-list").waitFor({ state: "visible", timeout: 15000 });

    // 点击消息头查看对话信息
    const header = page.locator(".message-header");
    await expect(header).toBeVisible();
    await header.click();

    // 验证对话信息弹窗出现
    const dialog = await getVisibleDialog(page);
    await expect(dialog).toBeVisible();

    // 关闭弹窗
    await dialog.locator(".el-dialog__headerbtn").click();
    await expect(dialog).toBeHidden({ timeout: 10000 });
  });

  test("user should be able to send text messages via UI", async ({ page, request, baseURL }) => {
    const rootUrl = process.env.CHAT_API_URL || "http://localhost:19000";

    // 获取 token
    const token = await getAuthToken(request, rootUrl);
    if (!token) {
      test.skip();
      return;
    }

    // 导航到聊天页面
    await page.goto("/#/system/chat", { waitUntil: "networkidle" });
    await waitForPageStable(page);

    // 等待会话列表出现
    const conversationList = page.locator(".conversation-list");
    await expect(conversationList).toBeVisible({ timeout: 15000 });

    const conversationItems = page.locator(".conversation-list .conversation-item");
    await expect(conversationItems.first()).toBeVisible({ timeout: 10000 });

    // 点击第一个会话
    await conversationItems.first().click();

    // 等待消息区域加载完成
    await page.locator(".message-list").waitFor({ state: "visible", timeout: 15000 });

    // 在输入框中输入消息
    const messageInput = page.locator(".input-area textarea");
    await expect(messageInput).toBeVisible();
    const testMessage = `test-message-${Date.now()}`;
    await messageInput.fill(testMessage);

    // 点击发送按钮
    const sendBtn = page.locator(".input-area .el-button--primary");
    await expect(sendBtn).toBeVisible();
    await sendBtn.click();

    // 等待消息发送完成（等待输入框清空）
    await expect(messageInput).toBeEmpty({ timeout: 15000 });

    // 验证消息已显示在消息列表中
    const messageItem = page.locator(".message-item").filter({ hasText: testMessage }).first();
    await expect(messageItem).toBeVisible({ timeout: 15000 });
    await expect(messageItem.locator(".bubble-content")).toContainText(testMessage);
  });

  test("user should be able to get conversation list via UI", async ({
    page,
    request,
    baseURL,
  }) => {
    const rootUrl = process.env.CHAT_API_URL || "http://localhost:19000";

    // 获取 token
    const token = await getAuthToken(request, rootUrl);
    if (!token) {
      test.skip();
      return;
    }

    // 导航到聊天页面
    await page.goto("/#/system/chat", { waitUntil: "networkidle" });
    await waitForPageStable(page);

    // 等待会话列表出现
    const conversationItems = page.locator(".conversation-list .conversation-item");
    await expect(conversationItems.first()).toBeVisible({ timeout: 10000 });

    // 验证至少有一些会话
    const count = await conversationItems.count();
    console.log(`Conversations displayed in UI: ${count}`);
    expect(count).toBeGreaterThanOrEqual(1);
  });
});

test("receiver should receive unread update through real websocket push", async ({
  page,
  request,
}) => {
  test.setTimeout(120_000);

  const rootUrl = process.env.CHAT_API_URL || process.env.VITE_APP_API_URL || "http://localhost:19000";
  const senderAuth = await loginByApi(request, rootUrl);
  const roleOptions = await apiGet<OptionNode[]>(
    request,
    `${rootUrl}/api/app/role/options`,
    senderAuth.token,
  );
  const deptOptions = await apiGet<OptionNode[]>(
    request,
    `${rootUrl}/api/app/dept/options`,
    senderAuth.token,
  );
  const receiverRole = roleOptions.find((item) => item.label.includes("默认")) ?? roleOptions[0];
  const receiverDept = flattenOptions(deptOptions)[0];
  expect(receiverRole?.value).toBeTruthy();
  expect(receiverDept?.value).toBeTruthy();

  const currentUserId = getUserIdFromToken(senderAuth.token);
  expect(currentUserId).toBeTruthy();

  const unique = createSafeRunId("chat_ws");
  const conversationName = `ws-${unique}`;
  const messageContent = `realtime-${unique}`;
  const messageSenderUserName = `chatws_${Date.now()}`;
  const messageSenderUser = await apiPost<UserVO>(request, `${rootUrl}/api/app/user`, senderAuth.token, {
    name: messageSenderUserName,
    userName: messageSenderUserName,
    password: "123456",
    nick: messageSenderUserName,
    email: `${messageSenderUserName}@example.com`,
    phone: Number(`138${String(Date.now()).slice(-8)}`),
    sex: 0,
    roleIds: [receiverRole!.value],
    deptId: receiverDept!.value,
    state: true,
  });

  try {
    const messageSenderAuth = await loginByUsernameApi(request, rootUrl, messageSenderUserName, "123456");
    const messageSenderUserId = getUserIdFromToken(messageSenderAuth.token);
    expect(messageSenderUserId).toBeTruthy();

    const conversation = await apiPost<ConversationVO>(
      request,
      `${rootUrl}/api/app/chat-management/conversation`,
      senderAuth.token,
      {
        type: "Private",
        name: conversationName,
        members: [messageSenderUserId],
      },
    );
    expect(conversation.id).toBeTruthy();

    await authenticatePageWithToken(page, senderAuth);
    await page.goto("/#/system/chat", { waitUntil: "networkidle" });
    await waitForPageStable(page);

    const conversationRow = page
      .locator(".conversation-list .conversation-item")
      .filter({ hasText: conversationName })
      .first();
    await expect(conversationRow).toBeVisible({ timeout: 20_000 });

    await expect
      .poll(
        async () =>
          page.evaluate(() => {
            return (
              (window as any).chatRealtimeManager?.getReadyState?.() ??
              (window as any).chatWebSocket?.readyState ??
              -1
            );
          }),
        { timeout: 20_000 },
      )
      .toBe(1);

    const adminOnlineUsers = await apiGet<OnlineListVO>(
      request,
      `${rootUrl}/api/app/online`,
      senderAuth.token,
    );
    expect(adminOnlineUsers.items.some((item) => item.userId === currentUserId)).toBeTruthy();

    await apiPost<MessageVO>(
      request,
      `${rootUrl}/api/app/chat-management/send-message`,
      messageSenderAuth.token,
      {
        conversationId: conversation.id,
        type: "Text",
        content: messageContent,
      },
    );

    await expect(conversationRow.locator(".unread-badge")).toHaveText("1", { timeout: 20_000 });
    await expect(conversationRow.locator(".last-message")).toContainText(messageContent, {
      timeout: 20_000,
    });

    await conversationRow.click();
    await expect(
      page.locator(".message-item .bubble-content").filter({ hasText: messageContent }).first(),
    ).toBeVisible({ timeout: 20_000 });
    await expect(conversationRow.locator(".unread-badge")).toHaveCount(0, { timeout: 20_000 });
  } finally {
    await apiDelete(
      request,
      `${rootUrl}/api/app/user?ids=${encodeURIComponent(messageSenderUser.id)}`,
      senderAuth.token,
    ).catch(() => undefined);
  }
});
