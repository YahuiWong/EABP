using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.PaymentManagement.Domain.Models;
using E.ABP.Modules.PaymentManagement.Domain.Repositories;
using E.ABP.Modules.PaymentManagement.Domain.Shared.Enums;
using SqlSugar;
using Volo.Abp.DependencyInjection;

namespace E.ABP.Modules.PaymentManagement.SqlSugarCore.Stores;

public class SqlSugarPaymentRequestStore : IPaymentRequestStore, ITransientDependency
{
    private readonly ISqlSugarDbContext _dbContext;

    public SqlSugarPaymentRequestStore(ISqlSugarDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<PaymentRequest>> GetListAsync(Guid? tenantId, Guid? userId, PaymentRequestStatus? status, string? keyword)
    {
        var normalizedKeyword = string.IsNullOrWhiteSpace(keyword) ? null : keyword.Trim();

        var items = await _dbContext.SqlSugarClient.Queryable<PaymentRequest>()
            .WhereIF(tenantId.HasValue, x => x.TenantId == tenantId!.Value)
            .WhereIF(userId.HasValue, x => x.UserId == userId!.Value)
            .WhereIF(status.HasValue, x => x.Status == status!.Value)
            .WhereIF(!string.IsNullOrWhiteSpace(normalizedKeyword), x => x.OrderNo.Contains(normalizedKeyword!) || x.PlanCode.Contains(normalizedKeyword!) || x.Provider.Contains(normalizedKeyword!))
            .OrderBy(x => x.CreationTime, OrderByType.Desc)
            .ToListAsync();

        return items;
    }

    public async Task<PaymentRequest?> FindByIdAsync(Guid id)
    {
        var entity = await _dbContext.SqlSugarClient.Queryable<PaymentRequest>()
            .FirstAsync(x => x.Id == id);
        return entity;
    }

    public async Task<PaymentRequest?> FindByOrderNoAsync(string orderNo)
    {
        var normalizedOrderNo = orderNo.Trim();
        var entity = await _dbContext.SqlSugarClient.Queryable<PaymentRequest>()
            .FirstAsync(x => x.OrderNo == normalizedOrderNo);
        return entity;
    }

    public async Task<PaymentRequest?> FindByExternalTradeNoAsync(string provider, string externalTradeNo)
    {
        var normalizedProvider = provider.Trim();
        var normalizedExternalTradeNo = externalTradeNo.Trim();
        var entity = await _dbContext.SqlSugarClient.Queryable<PaymentRequest>()
            .FirstAsync(x => x.Provider == normalizedProvider && x.ExternalTradeNo == normalizedExternalTradeNo);
        return entity;
    }

    public Task UpsertAsync(PaymentRequest entity)
    {
        entity.OrderNo = entity.OrderNo.Trim();
        entity.PlanCode = entity.PlanCode.Trim();
        entity.Provider = string.IsNullOrWhiteSpace(entity.Provider) ? "Mock" : entity.Provider.Trim();
        entity.Currency = string.IsNullOrWhiteSpace(entity.Currency) ? "CNY" : entity.Currency.Trim().ToUpperInvariant();
        entity.ExternalTradeNo = string.IsNullOrWhiteSpace(entity.ExternalTradeNo) ? null : entity.ExternalTradeNo.Trim();
        entity.CallbackPayload = string.IsNullOrWhiteSpace(entity.CallbackPayload) ? null : entity.CallbackPayload.Trim();
        entity.FailReason = string.IsNullOrWhiteSpace(entity.FailReason) ? null : entity.FailReason.Trim();

        return _dbContext.SqlSugarClient.Storageable(entity)
            .WhereColumns(x => x.Id)
            .ExecuteCommandAsync();
    }
}
