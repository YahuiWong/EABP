import { expect, test as setup } from "@playwright/test";
import { loginWithPassword } from "./helpers/app";
import { readApiEnvelope } from "./helpers/auth";

const authFile = "tests/e2e/.auth/user.json";
const loginEmail = process.env.PLAYWRIGHT_LOGIN_EMAIL || "admin@example.com";
const loginPassword = process.env.PLAYWRIGHT_LOGIN_PASSWORD || "123456";

setup("authenticate by api and persist browser state", async ({ page, request, baseURL }) => {
  const payload = await loginWithPassword(request, baseURL!, loginEmail, loginPassword);
  const userInfoResponse = await request.get(`${baseURL}/api/app/account`, {
    headers: {
      Authorization: `Bearer ${payload.token}`,
    },
  });
  const userInfoPayload = await readApiEnvelope<Record<string, unknown>>(userInfoResponse);

  await page.goto("/#/login");
  await page.evaluate(
    ({ token, refreshToken, userInfo }) => {
      localStorage.setItem("access_token", token);
      localStorage.setItem("refresh_token", refreshToken);
      localStorage.setItem("userInfo", JSON.stringify(userInfo));
    },
    {
      token: payload.token,
      refreshToken: payload.refreshToken,
      userInfo: userInfoPayload.data,
    },
  );
  await expect.poll(async () => {
    return page.evaluate(() => {
      return {
        token: localStorage.getItem("access_token"),
        refreshToken: localStorage.getItem("refresh_token"),
        userInfo: localStorage.getItem("userInfo"),
      };
    });
  }).toEqual({
    token: payload.token,
    refreshToken: payload.refreshToken,
    userInfo: JSON.stringify(userInfoPayload.data),
  });

  // 等待一下确保所有状态都已保存
  await page.waitForTimeout(200);

  // 保存认证状态
  await page.context().storageState({ path: authFile });
  console.log("Auth state saved to", authFile);
});
