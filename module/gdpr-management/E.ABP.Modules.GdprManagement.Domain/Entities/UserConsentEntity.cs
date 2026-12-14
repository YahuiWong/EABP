using SqlSugar;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace E.ABP.Modules.GdprManagement.Domain.Entities;

[SugarTable("gdpr_user_consent")]
public class UserConsentEntity : AggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }
    public Guid UserId { get; protected set; }
    public ConsentPurpose Purpose { get; protected set; }
    public int ConsentVersion { get; protected set; }
    public string? IpAddress { get; protected set; }
    public DateTime ConsentTime { get; protected set; }
    public DateTime? ExpirationTime { get; set; }

    public UserConsentEntity()
    {
    }

    private UserConsentEntity(
        Guid id,
        Guid userId,
        ConsentPurpose purpose,
        int consentVersion,
        string? ipAddress = null)
    {
        Id = id;
        UserId = userId;
        Purpose = purpose;
        ConsentVersion = consentVersion;
        IpAddress = ipAddress;
        ConsentTime = DateTime.UtcNow;
    }

    public static UserConsentEntity Create(
        Guid id,
        Guid userId,
        ConsentPurpose purpose,
        int consentVersion,
        string? ipAddress = null)
    {
        return new UserConsentEntity(id, userId, purpose, consentVersion, ipAddress);
    }
}
