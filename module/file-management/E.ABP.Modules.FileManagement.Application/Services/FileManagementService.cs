using E.ABP.Modules.FileManagement.Application.Contracts.Dtos;
using E.ABP.Modules.FileManagement.Application.Contracts.IServices;
using E.ABP.Framework.BlobStoring;
using E.ABP.Modules.FileManagement.Domain.Models;
using E.ABP.Modules.FileManagement.Domain.Repositories;
using Volo.Abp.Application.Services;

namespace E.ABP.Modules.FileManagement.Application.Services;

public class FileManagementService : ApplicationService, IFileManagementService
{
    private readonly IFileMetadataStore _fileMetadataStore;
    private readonly IBlobProviderResolver _blobProviderResolver;

    public FileManagementService(IFileMetadataStore fileMetadataStore, IBlobProviderResolver blobProviderResolver)
    {
        _fileMetadataStore = fileMetadataStore;
        _blobProviderResolver = blobProviderResolver;
    }

    public async Task<FileMetadataDto> UploadAsync(UploadFileInput input)
    {
        if (string.IsNullOrWhiteSpace(input.FileName))
        {
            throw new UserFriendlyException("File name cannot be empty.");
        }

        if (input.Content.Length == 0)
        {
            throw new UserFriendlyException("File content cannot be empty.");
        }

        var providerName = string.IsNullOrWhiteSpace(input.ProviderName) ? "in-memory" : input.ProviderName.Trim();
        var provider = _blobProviderResolver.Resolve(providerName);

        var metadata = new FileObjectMetadata
        {
            Id = Guid.NewGuid(),
            FileName = input.FileName,
            ContentType = string.IsNullOrWhiteSpace(input.ContentType) ? "application/octet-stream" : input.ContentType,
            Size = input.Content.LongLength,
            ProviderName = provider.Name,
            TenantId = input.TenantId,
            BlobName = BuildBlobName(input.FileName)
        };

        await using var stream = new MemoryStream(input.Content, writable: false);
        await provider.SaveAsync(metadata.BlobName, stream, metadata.ContentType);
        await _fileMetadataStore.AddAsync(metadata);

        return MapToDto(metadata);
    }

    public async Task<FileContentDto> GetAsync(Guid id)
    {
        var metadata = await _fileMetadataStore.GetAsync(id);
        if (metadata is null)
        {
            throw new UserFriendlyException("File not found.");
        }

        var provider = _blobProviderResolver.Resolve(metadata.ProviderName);
        await using var stream = await provider.GetAsync(metadata.BlobName);
        if (stream is null)
        {
            throw new UserFriendlyException("File content not found.");
        }

        using var ms = new MemoryStream();
        await stream.CopyToAsync(ms);

        return new FileContentDto
        {
            Metadata = MapToDto(metadata),
            Content = ms.ToArray()
        };
    }

    public async Task DeleteAsync(Guid id)
    {
        var metadata = await _fileMetadataStore.GetAsync(id);
        if (metadata is null)
        {
            return;
        }

        var provider = _blobProviderResolver.Resolve(metadata.ProviderName);
        await provider.DeleteAsync(metadata.BlobName);
        await _fileMetadataStore.DeleteAsync(id);
    }

    private static FileMetadataDto MapToDto(FileObjectMetadata metadata)
    {
        return new FileMetadataDto
        {
            Id = metadata.Id,
            FileName = metadata.FileName,
            ContentType = metadata.ContentType,
            Size = metadata.Size,
            ProviderName = metadata.ProviderName,
            TenantId = metadata.TenantId,
            CreationTime = metadata.CreationTime
        };
    }

    private static string BuildBlobName(string fileName)
    {
        var extension = Path.GetExtension(fileName);
        return $"{DateTime.UtcNow:yyyyMMdd}/{Guid.NewGuid():N}{extension}";
    }
}
