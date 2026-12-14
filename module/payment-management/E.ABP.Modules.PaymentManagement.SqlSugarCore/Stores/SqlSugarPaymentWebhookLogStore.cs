using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.PaymentManagement.Domain.Models;
using E.ABP.Modules.PaymentManagement.Domain.Repositories;
using SqlSugar;
using Volo.Abp.DependencyInjection;

namespace E.ABP.Modules.PaymentManagement.SqlSugarCore.Stores;

public class SqlSugarPaymentWebhookLogStore : IPaymentWebhookLogStore, ITransientDependency
{
    private readonly ISqlSugarDbContext _dbContext;

    public SqlSugarPaymentWebhookLogStore(ISqlSugarDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<PaymentWebhookLog>> GetListAsync(string? provider)
    {
        var normalizedProvider = string.IsNullOrWhiteSpace(provider) ? null : provider.Trim();
        var items = await _dbContext.SqlSugarClient.Queryable<PaymentWebhookLog>()
            .WhereIF(!string.IsNullOrWhiteSpace(normalizedProvider), x => x.Provider == normalizedProvider)
            .OrderBy(x => x.CreationTime, OrderByType.Desc)
            .ToListAsync();

        return items;
    }

    public async Task<PaymentWebhookLog?> FindByProviderEventTradeNoAsync(string provider, string eventName, string? externalTradeNo)
    {
        var normalizedProvider = provider.Trim();
        var normalizedEventName = eventName.Trim();
        var normalizedExternalTradeNo = string.IsNullOrWhiteSpace(externalTradeNo) ? string.Empty : externalTradeNo.Trim();

        var entity = await _dbContext.SqlSugarClient.Queryable<PaymentWebhookLog>()
            .FirstAsync(x => x.Provider == normalizedProvider
                             && x.EventName == normalizedEventName
                             && (x.ExternalTradeNo ?? string.Empty) == normalizedExternalTradeNo);
        return entity;
    }

    public Task AddAsync(PaymentWebhookLog entity)
    {
        entity.Provider = entity.Provider.Trim();
        entity.EventName = entity.EventName.Trim();
        entity.ExternalTradeNo = string.IsNullOrWhiteSpace(entity.ExternalTradeNo) ? null : entity.ExternalTradeNo.Trim();
        entity.Signature = string.IsNullOrWhiteSpace(entity.Signature) ? null : entity.Signature.Trim();
        entity.Timestamp = string.IsNullOrWhiteSpace(entity.Timestamp) ? null : entity.Timestamp.Trim();
        entity.Payload = entity.Payload.Trim();
        entity.ResultMessage = string.IsNullOrWhiteSpace(entity.ResultMessage) ? null : entity.ResultMessage.Trim();

        return _dbContext.SqlSugarClient.Insertable(entity).ExecuteCommandAsync();
    }
}
