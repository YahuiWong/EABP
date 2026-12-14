using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.PaymentManagement.Domain.Models;
using E.ABP.Modules.PaymentManagement.Domain.Shared.Enums;
using E.ABP.Modules.PaymentManagement.SqlSugarCore.Stores;
using SqlSugar;
using Shouldly;

namespace E.ABP.Modules.PaymentManagement.Application.Test;

public class PaymentSqlSugarStoreTests
{
    [Fact]
    public async Task Stores_Should_Persist_And_Query()
    {
        using var db = new SqliteTestDbContext();
        db.SqlSugarClient.DbMaintenance.CreateDatabase();
        db.SqlSugarClient.CodeFirst.InitTables<PaymentPlan, PaymentRequest, PaymentWebhookLog>();

        var planStore = new SqlSugarPaymentPlanStore(db);
        var requestStore = new SqlSugarPaymentRequestStore(db);
        var logStore = new SqlSugarPaymentWebhookLogStore(db);

        var planId = Guid.NewGuid();
        await planStore.UpsertAsync(new PaymentPlan { Id = planId, Code = "basic", Name = "Basic", Amount = 20 });

        var requestId = Guid.NewGuid();
        await requestStore.UpsertAsync(new PaymentRequest
        {
            Id = requestId,
            OrderNo = "PO001",
            PlanCode = "basic",
            Amount = 20,
            Provider = "MockPay",
            Status = PaymentRequestStatus.Pending
        });

        await logStore.AddAsync(new PaymentWebhookLog
        {
            Id = Guid.NewGuid(),
            Provider = "MockPay",
            EventName = "payment.succeeded",
            ExternalTradeNo = "T-001",
            Signature = "abc",
            Timestamp = "1773031111",
            IsSignatureValid = true,
            Payload = "{}",
            IsHandled = true
        });

        (await planStore.FindByCodeAsync("basic")).ShouldNotBeNull();
        (await requestStore.FindByOrderNoAsync("PO001")).ShouldNotBeNull();
        var logs = await logStore.GetListAsync("MockPay");
        logs.Count.ShouldBe(1);
        logs[0].Signature.ShouldBe("abc");
        logs[0].IsSignatureValid.ShouldBeTrue();
    }

    private sealed class SqliteTestDbContext : ISqlSugarDbContext, IDisposable
    {
        private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"eabp-payment-store-{Guid.NewGuid():N}.db");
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
