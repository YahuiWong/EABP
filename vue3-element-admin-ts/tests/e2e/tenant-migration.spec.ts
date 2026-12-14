import { expect, test, type APIRequestContext } from '@playwright/test';
import { apiDelete, apiGet, apiPost, createSafeRunId, loginByApi } from './helpers/app';

type TenantRecord = {
  id: string;
  name: string;
};

type TenantConnectionConfig = {
  id: string;
  tenantId: string;
  serviceName?: string;
  connectionName: string;
  connectionString: string;
};

type TenantDbMigrationRequestResult = {
  requestId: string;
  tenantId: string;
  serviceName: string;
  mode: string;
  targetVersion?: string | null;
  status: string;
  retryCount: number;
  requestedAt: string;
};

type TenantDbMigrationSyncRecord = {
  id: string;
  requestId: string;
  tenantId: string;
  serviceName: string;
  status: string;
  retryCount: number;
  currentVersion?: string | null;
  completedAt?: string | null;
  lastError?: string | null;
  lastMessage?: string | null;
};

type PageResult<T> = {
  totalCount: number;
  items: T[];
};

async function apiPut<T>(request: APIRequestContext, url: string, token: string, data: unknown): Promise<T> {
  const response = await request.put(url, {
    headers: {
      Authorization: `Bearer ${token}`,
      'Content-Type': 'application/json',
    },
    data,
  });

  expect(response.ok()).toBeTruthy();
  const payload = (await response.json()) as { success: boolean; data: T };
  expect(payload.success).toBeTruthy();
  return payload.data;
}

async function pollSyncRecord(
  request: APIRequestContext,
  rootUrl: string,
  token: string,
  tenantId: string,
  requestId: string,
  expectedStatus: string,
  timeoutMs = 60000,
): Promise<TenantDbMigrationSyncRecord> {
  const deadline = Date.now() + timeoutMs;
  while (Date.now() < deadline) {
    const page = await apiGet<PageResult<TenantDbMigrationSyncRecord>>(
      request,
      `${rootUrl}/api/app/tenant-management/db-migration/sync-records?tenantId=${tenantId}&serviceName=cms&skipCount=1&maxResultCount=20`,
      token,
    );
    const record = page.items.find((item) => item.requestId === requestId);
    if (record?.status === expectedStatus) {
      return record;
    }
    await new Promise((resolve) => setTimeout(resolve, 2000));
  }

  throw new Error(`sync record ${requestId} did not reach status ${expectedStatus} within ${timeoutMs}ms`);
}

test.describe('tenant migration regression', () => {
  test('tenant cms migration should fail then succeed after connection fix and retry', async ({ request, baseURL }) => {
    const rootUrl = baseURL!;
    const { token } = await loginByApi(request, rootUrl);
    const unique = createSafeRunId('tenant_mig');
    const tenantName = `tenant-${unique}`;
    const databaseName = `e2e_cms_mig_${Date.now()}`;
    const dbHost = process.env.PLAYWRIGHT_TENANT_DB_HOST || '127.0.0.1';
    const dbPort = process.env.PLAYWRIGHT_TENANT_DB_PORT || '55432';
    const validConnectionString = `Host=${dbHost};Port=${dbPort};Database=${databaseName};Username=eabp;Password=eabp`;

    const tenant = await apiPost<TenantRecord>(request, `${rootUrl}/api/app/tenant-management`, token, {
      name: tenantName,
      isActive: true,
      description: 'tenant migration e2e',
    });

    let connectionConfigId = '';
    try {
      const connectionConfig = await apiPost<TenantConnectionConfig>(
        request,
        `${rootUrl}/api/app/tenant-management/connection-config`,
        token,
        {
          tenantId: tenant.id,
          serviceName: 'cms',
          connectionName: 'Default',
          connectionString: 'Host=127.0.0.1;Port=1;Database=broken;Username=eabp;Password=eabp',
          dbType: 'PostgreSQL',
          isEnabled: true,
          description: 'broken for retry test',
        },
      );
      connectionConfigId = connectionConfig.id;

      const failedRequest = await apiPost<TenantDbMigrationRequestResult>(
        request,
        `${rootUrl}/api/app/tenant-management/db-migration/request`,
        token,
        {
          tenantId: tenant.id,
          serviceName: 'cms',
          mode: 'All',
          moduleNames: [],
        },
      );
      expect(failedRequest.requestId).toBeTruthy();

      const failedRecord = await pollSyncRecord(
        request,
        rootUrl,
        token,
        tenant.id,
        failedRequest.requestId,
        'Failed',
      );
      expect(failedRecord.lastError || failedRecord.lastMessage).toBeTruthy();

      await apiPut<TenantConnectionConfig>(
        request,
        `${rootUrl}/api/app/tenant-management/connection-config/${connectionConfigId}`,
        token,
        {
          serviceName: 'cms',
          connectionName: 'Default',
          connectionString: validConnectionString,
          dbType: 'PostgreSQL',
          isEnabled: true,
          description: 'fixed for retry test',
        },
      );

      const retryRequest = await apiPost<TenantDbMigrationRequestResult>(
        request,
        `${rootUrl}/api/app/tenant-management/db-migration/retry`,
        token,
        {
          syncRecordId: failedRecord.id,
          force: false,
        },
      );
      expect(retryRequest.requestId).toBeTruthy();
      expect(retryRequest.retryCount).toBeGreaterThanOrEqual(1);

      const succeededRecord = await pollSyncRecord(
        request,
        rootUrl,
        token,
        tenant.id,
        retryRequest.requestId,
        'Succeeded',
      );
      expect(succeededRecord.completedAt).toBeTruthy();
    } finally {
      if (connectionConfigId) {
        await apiDelete(
          request,
          `${rootUrl}/api/app/tenant-management/connection-config/${connectionConfigId}`,
          token,
        ).catch(() => undefined);
      }
      await apiDelete(request, `${rootUrl}/api/app/tenant-management/${tenant.id}`, token).catch(() => undefined);
    }
  });
});
