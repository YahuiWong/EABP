namespace E.ABP.Modules.FileManagement.Application.Contracts.Dtos;

public class FileContentDto
{
    public FileMetadataDto Metadata { get; set; } = new();

    public byte[] Content { get; set; } = Array.Empty<byte>();
}
