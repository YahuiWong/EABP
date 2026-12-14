using E.ABP.Modules.FileManagement.Application.Contracts.Dtos;
using Volo.Abp.Application.Services;

namespace E.ABP.Modules.FileManagement.Application.Contracts.IServices;

public interface IFileManagementService : IApplicationService, IRemoteService
{
    Task<FileMetadataDto> UploadAsync(UploadFileInput input);

    Task<FileContentDto> GetAsync(Guid id);

    Task DeleteAsync(Guid id);
}
