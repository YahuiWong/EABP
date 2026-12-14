namespace E.ABP.Modules.GdprManagement.Application.Contracts.Dtos;

/// <summary>
/// Download info for a completed GDPR export. The controller streams the actual file.
/// </summary>
public class GdprExportDownloadDto
{
    public Guid RequestId { get; set; }
    public string StorageKey { get; set; } = default!; // MinIO/S3 key
    public string FileName { get; set; } = default!;
    public string ContentType { get; set; } = "application/json";
}
