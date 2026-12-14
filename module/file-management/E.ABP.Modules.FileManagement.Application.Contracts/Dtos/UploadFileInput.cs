namespace E.ABP.Modules.FileManagement.Application.Contracts.Dtos;

public class UploadFileInput
{
    public string FileName { get; set; } = string.Empty;

    public string ContentType { get; set; } = "application/octet-stream";

    public byte[] Content { get; set; } = Array.Empty<byte>();

    public string? ProviderName { get; set; }

    public Guid? TenantId { get; set; }
}
