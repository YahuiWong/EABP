using SqlSugar;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace E.ABP.Modules.GdprManagement.Domain.Entities;

[SugarTable("gdpr_personal_data_request")]
public class PersonalDataRequestEntity : AggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }
    public Guid UserId { get; protected set; }
    public DataRequestType RequestType { get; protected set; }
    public RequestStatus Status { get; protected set; }
    public DateTime RequestedTime { get; protected set; }
    public DateTime? CompletedTime { get; set; }
    public string? ErrorDetail { get; protected set; }
    public string? ExportStorageKey { get; protected set; } // MinIO/S3 storage key for export file

    public PersonalDataRequestEntity()
    {
    }

    private PersonalDataRequestEntity(
        Guid id,
        Guid userId,
        DataRequestType requestType)
    {
        Id = id;
        UserId = userId;
        RequestType = requestType;
        Status = RequestStatus.Pending;
        RequestedTime = DateTime.UtcNow;
    }

    public static PersonalDataRequestEntity Create(
        Guid id,
        Guid userId,
        DataRequestType requestType)
    {
        return new PersonalDataRequestEntity(id, userId, requestType);
    }

    public void MarkAsProcessing()
    {
        Status = RequestStatus.Processing;
    }

    public void MarkAsCompleted(string? storageKey = null)
    {
        Status = RequestStatus.Completed;
        CompletedTime = DateTime.UtcNow;
        ExportStorageKey = storageKey;
    }

    public void MarkAsFailed(string errorDetail)
    {
        Status = RequestStatus.Failed;
        CompletedTime = DateTime.UtcNow;
        ErrorDetail = errorDetail;
    }

    public void Cancel(string reason)
    {
        Status = RequestStatus.Failed;
        CompletedTime = DateTime.UtcNow;
        ErrorDetail = $"Cancelled: {reason}";
    }
}
