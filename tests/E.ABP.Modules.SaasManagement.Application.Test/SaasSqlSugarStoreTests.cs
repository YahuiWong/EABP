using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.SaasManagement.Domain.Models;
using E.ABP.Modules.SaasManagement.SqlSugarCore.Stores;
using SqlSugar;
using Shouldly;

namespace E.ABP.Modules.SaasManagement.Application.Test;

public class SaasSqlSugarStoreTests
{
    [Fact]
    public async Task Stores_Should_Persist_And_Query()
    {
        using var db = new SqliteTestDbContext();
        db.SqlSugarClient.DbMaintenance.CreateDatabase();
        db.SqlSugarClient.CodeFirst.InitTables<SaasPlan, TenantSubscription, TenantUsage, SaasBillingRecord>();

        var planStore = new SqlSugarSaasPlanStore(db);
        var subscriptionStore = new SqlSugarTenantSubscriptionStore(db);
        var usageStore = new SqlSugarTenantUsageStore(db);
        var billingStore = new SqlSugarSaasBillingRecordStore(db);

        var tenantId = Guid.NewGuid();
        await planStore.UpsertAsync(new SaasPlan { Id = Guid.NewGuid(), Code = "pro", Name = "Pro", Price = 99 });
        await subscriptionStore.UpsertAsync(new TenantSubscription { Id = Guid.NewGuid(), TenantId = tenantId, PlanCode = "pro" });
        await usageStore.UpsertAsync(new TenantUsage { TenantId = tenantId, UsedUsers = 3 });
        await billingStore.AddAsync(new SaasBillingRecord { Id = Guid.NewGuid(), TenantId = tenantId, PlanCode = "pro", Action = "Subscribe", Amount = 99, BillingPeriod = "Monthly" });

        (await planStore.FindByCodeAsync("pro")).ShouldNotBeNull();
        (await subscriptionStore.FindByTenantIdAsync(tenantId)).ShouldNotBeNull();
        (await usageStore.FindByTenantIdAsync(tenantId))!.UsedUsers.ShouldBe(3);
        (await billingStore.GetListAsync(tenantId)).Count.ShouldBe(1);
    }

    private sealed class SqliteTestDbContext : ISqlSugarDbContext, IDisposable
    {
        private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"eabp-saas-store-{Guid.NewGuid():N}.db");
        public ISqlSugarClient SqlSugarClient { get; }

        public SqliteTestDbContext()
        {
            SqlSugarClient = new SqlSugarScope(new ConnectionConfig
            {
                DbType = DbType.Sqlite,
                ConnectionString = $"DataSource={_dbPath}",
                IsAutoCloseConnection = true,
                InitKeyType = InitKeyType.Attribute
            });
        }

        public ISqlSugarClient GetConnectionClient(string? connectionName = null) => SqlSugarClient;
        public void BackupDataBase() { }

        public void Dispose()
        {
            try
            {
                if (File.Exists(_dbPath))
                {
                    File.Delete(_dbPath);
                }
            }
            catch
            {
                // ignore file cleanup failures in tests
            }
        }
    }
}
