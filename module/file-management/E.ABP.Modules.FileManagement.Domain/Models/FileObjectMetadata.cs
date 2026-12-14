using E.ABP.Modules.FileManagement.Domain.Shared.Enums;
using SqlSugar;

namespace E.ABP.Modules.FileManagement.Domain.Models;

[SugarTable("sys_file_object_metadata")]
public class FileObjectMetadata
{
    [SugarColumn(IsPrimaryKey = true)]
    public Guid Id { get; set; }

    public string FileName { get; set; } = string.Empty;

    public string BlobName { get; set; } = string.Empty;

    public string ContentType { get; set; } = "application/octet-stream";

    public long Size { get; set; }

    public string ProviderName { get; set; } = FileStorageProviderType.InMemory.ToString().ToLowerInvariant();

    [SugarColumn(IsNullable = true)]
    public Guid? TenantId { get; set; }

    public DateTime CreationTime { get; set; } = DateTime.UtcNow;
}
