using Volo.Abp.Application.Dtos;

namespace E.ABP.Modules.GdprManagement.Application.Contracts.Dtos;

public class ConsentDto : EntityDto<Guid>
{
    public Guid UserId { get; set; }
    public ConsentPurpose Purpose { get; set; }
    public int ConsentVersion { get; set; }
    public string? IpAddress { get; set; }
    public DateTime ConsentTime { get; set; }
    public DateTime? ExpirationTime { get; set; }
}
