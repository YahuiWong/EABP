using E.ABP.Modules.FileManagement.Domain.Models;

namespace E.ABP.Modules.FileManagement.Domain.Repositories;

public interface IFileMetadataStore
{
    Task AddAsync(FileObjectMetadata metadata);

    Task<FileObjectMetadata?> GetAsync(Guid id);

    Task DeleteAsync(Guid id);
}
