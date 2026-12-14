using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using E.ABP.Framework.Rbac.Application.Contracts.Dtos.FileManager;

namespace E.ABP.Framework.Rbac.Application.Contracts.IServices
{
    public interface IFileService : IApplicationService
    {
        /// <summary>
        /// 下载文件,支持缩略图
        /// </summary>
        /// <returns></returns>
        Task<IActionResult> Get([FromRoute] Guid code, [FromRoute] bool? isThumbnail);

        /// <summary>
        /// 上传文件
        /// </summary>
        /// <returns></returns>
        Task<List<FileGetListOutputDto>> Post([FromForm] IFormFileCollection file);

        Task<PagedResultDto<FileGetListOutputDto>> GetListAsync([FromQuery] FileGetListInputVo input);

        Task DeleteAsync(Guid id);
    }
}
