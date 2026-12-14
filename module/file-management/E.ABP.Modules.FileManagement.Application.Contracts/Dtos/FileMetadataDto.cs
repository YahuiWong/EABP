using Volo.Abp.Application.Dtos;

namespace E.ABP.Modules.FileManagement.Application.Contracts.Dtos;

public class FileMetadataDto : EntityDto<Guid>
{
    public string FileName { get; set; } = string.Empty;

    public string ContentType { get; set; } = "application/octet-stream";

    public long Size { get; set; }

    public string ProviderName { get; set; } = string.Empty;

    public Guid? TenantId { get; set; }

    public DateTime CreationTime { get; set; }
}
