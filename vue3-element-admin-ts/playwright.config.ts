import { defineConfig, devices } from '@playwright/test';

// VITE_APP_API_URL should point to the gateway
process.env.VITE_APP_API_URL = process.env.VITE_APP_API_URL || 'http://localhost:19000';

const localBaseURL = 'http://127.0.0.1:3010';
const baseURL = process.env.PLAYWRIGHT_BASE_URL || localBaseURL;
const useManagedLocalWebServer = baseURL === localBaseURL;

export default defineConfig({
  testDir: './tests/e2e',
  fullyParallel: false,
  forbidOnly: !!process.env.CI,
  retries: process.env.CI ? 2 : 0,
  workers: process.env.CI ? 1 : undefined,
  timeout: 60_000,
  expect: {
    timeout: 10_000,
  },
  reporter: [['list'], ['html', { open: 'never' }]],
  webServer: useManagedLocalWebServer
    ? {
        command: 'npm run dev -- --host 127.0.0.1 --port 3010',
        url: localBaseURL,
        reuseExistingServer: !process.env.CI,
        timeout: 120 * 1000,
      }
    : undefined,
  use: {
    baseURL,
    trace: 'retain-on-failure',
    screenshot: 'only-on-failure',
    video: 'retain-on-failure',
    ignoreHTTPSErrors: true,
  },
  projects: [
    {
      name: 'setup',
      testMatch: /auth\.setup\.ts/,
    },
    {
      name: 'chromium',
      testIgnore: /user-journey\/.*\.spec\.ts/,
      use: {
        ...devices['Desktop Chrome'],
        storageState: 'tests/e2e/.auth/user.json',
      },
      dependencies: ['setup'],
    },
    {
      name: 'chromium-user',
      testMatch: /user-journey\/.*\.spec\.ts/,
      use: {
        ...devices['Desktop Chrome'],
        storageState: { cookies: [], origins: [] },
      },
    },
  ],
});
