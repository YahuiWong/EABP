using E.ABP.Modules.GdprManagement.Domain.Entities;
using E.ABP.Modules.GdprManagement.Domain.Repositories;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;

namespace E.ABP.Modules.GdprManagement.SqlSugarCore.DataSeed;

/// <summary>
/// Seeds default GDPR retention policies on module initialization.
/// </summary>
public class GdprRetentionPoliciesSeed : IDataSeedContributor, ITransientDependency
{
    private readonly IRetentionPolicyRepository _policyRepo;

    public GdprRetentionPoliciesSeed(IRetentionPolicyRepository policyRepo)
    {
        _policyRepo = policyRepo;
    }

    public async Task SeedAsync(DataSeedContext context)
    {
        try
        {
            // Only seed if no policies exist
            var existing = await _policyRepo.GetListAsync();
            if (existing.Count > 0)
                return;
        }
        catch
        {
            // Table may not exist yet if CodeFirst is disabled or this is a fresh schema.
            // Skip seeding — policies will be created when the table becomes available.
            return;
        }

        var policies = new List<DataRetentionPolicyEntity>
        {
            DataRetentionPolicyEntity.Create(
                Guid.NewGuid(),
                "LoginLog",
                90, // 90 days retention
                "Anonymize"),
            DataRetentionPolicyEntity.Create(
                Guid.NewGuid(),
                "AuditEvent",
                365, // 1 year retention
                "Delete"),
            DataRetentionPolicyEntity.Create(
                Guid.NewGuid(),
                "ChatMessage",
                180, // 6 months retention
                "Anonymize"),
            DataRetentionPolicyEntity.Create(
                Guid.NewGuid(),
                "SysUser",
                -1, // Never auto-purge (GDPR data protected)
                "NeverPurge")
        };

        await _policyRepo.InsertRangeAsync(policies);
    }
}
