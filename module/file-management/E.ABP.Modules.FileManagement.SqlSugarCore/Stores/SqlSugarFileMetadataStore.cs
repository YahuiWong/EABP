using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.FileManagement.Domain.Models;
using E.ABP.Modules.FileManagement.Domain.Repositories;
using Volo.Abp.DependencyInjection;

namespace E.ABP.Modules.FileManagement.SqlSugarCore.Stores;

public class SqlSugarFileMetadataStore : IFileMetadataStore, ITransientDependency
{
    private readonly ISqlSugarDbContext _dbContext;

    public SqlSugarFileMetadataStore(ISqlSugarDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task AddAsync(FileObjectMetadata metadata)
    {
        metadata.FileName = metadata.FileName.Trim();
        metadata.BlobName = metadata.BlobName.Trim();
        metadata.ContentType = string.IsNullOrWhiteSpace(metadata.ContentType)
            ? "application/octet-stream"
            : metadata.ContentType.Trim();
        metadata.ProviderName = string.IsNullOrWhiteSpace(metadata.ProviderName)
            ? "in-memory"
            : metadata.ProviderName.Trim().ToLowerInvariant();
        metadata.CreationTime = metadata.CreationTime == default ? DateTime.UtcNow : metadata.CreationTime;
        return _dbContext.SqlSugarClient.Insertable(metadata).ExecuteCommandAsync();
    }

    public async Task<FileObjectMetadata?> GetAsync(Guid id)
    {
        return await _dbContext.SqlSugarClient.Queryable<FileObjectMetadata>()
            .FirstAsync(x => x.Id == id);
    }

    public Task DeleteAsync(Guid id)
    {
        return _dbContext.SqlSugarClient.Deleteable<FileObjectMetadata>()
            .Where(x => x.Id == id)
            .ExecuteCommandAsync();
    }
}
