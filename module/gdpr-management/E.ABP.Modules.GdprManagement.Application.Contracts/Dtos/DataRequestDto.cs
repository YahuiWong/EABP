using Volo.Abp.Application.Dtos;

namespace E.ABP.Modules.GdprManagement.Application.Contracts.Dtos;

public class DataRequestDto : EntityDto<Guid>
{
    public Guid UserId { get; set; }
    public DataRequestType RequestType { get; set; }
    public RequestStatus Status { get; set; }
    public DateTime RequestedTime { get; set; }
    public DateTime? CompletedTime { get; set; }
    public string? ErrorDetail { get; set; }
}
