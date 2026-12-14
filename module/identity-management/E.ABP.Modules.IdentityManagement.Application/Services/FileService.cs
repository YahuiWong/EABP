using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Mapster;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Guids;
using E.ABP.Framework.Core.Enums;
using E.ABP.Framework.Core.Helper;
using E.ABP.Framework.Rbac.Application.Contracts.Dtos.FileManager;
using E.ABP.Framework.Rbac.Application.Contracts.IServices;
using E.ABP.Framework.Rbac.Domain.Entities;
using E.ABP.Framework.Rbac.Domain.Managers;

namespace E.ABP.Framework.Rbac.Application.Services
{
    public class FileService : ApplicationService, IFileService
    {
        private readonly IRepository<SysFileAggregateRoot> _repository;
        private readonly FileManager _fileManager;

        public FileService(IRepository<SysFileAggregateRoot> repository, FileManager fileManager)
        {
            _repository = repository;
            _fileManager = fileManager;
        }

        /// <summary>
        /// 下载文件,支持缩略图
        /// </summary>
        /// <returns></returns>
        [Route("file/{code}/{isThumbnail?}")]
        public async Task<IActionResult> Get([FromRoute] Guid code, [FromRoute] bool? isThumbnail)
        {
            var file = await _repository.GetAsync(x => x.Id == code);
            var path = file?.GetQueryFileSavePath(isThumbnail);
            if (path is null || !File.Exists(path))
            {
                return new NotFoundResult();
            }
            var steam = await File.ReadAllBytesAsync(path);
            return new FileContentResult(steam, file.GetMimeMapping());
        }
        
        /// <summary>
        /// 上传文件
        /// </summary>
        /// <returns></returns>
        public async Task<List<FileGetListOutputDto>> Post([FromForm] IFormFileCollection file)
        {
            var entities = await _fileManager.CreateAsync(file);

            for (int i = 0; i < file.Count; i++)
            {
               var entity= entities[i];
               using (var steam = file[i].OpenReadStream())
               {
                   await _fileManager.SaveFileAsync(entity,steam); 
               }
            }
            return entities.Adapt<List<FileGetListOutputDto>>();
        }

        public async Task<PagedResultDto<FileGetListOutputDto>> GetListAsync([FromQuery] FileGetListInputVo input)
        {
            var queryable = await _repository.GetQueryableAsync();
            var normalizedKeyword = input.Keyword?.Trim();
            if (!string.IsNullOrWhiteSpace(normalizedKeyword))
            {
                queryable = queryable.Where(x => x.FileName.Contains(normalizedKeyword));
            }

            var totalCount = queryable.Count();
            var skipCount = Math.Max(0, input.SkipCount);
            var maxResultCount = input.MaxResultCount <= 0 ? 20 : input.MaxResultCount;
            var items = queryable
                .OrderByDescending(x => x.CreationTime)
                .Skip(skipCount)
                .Take(maxResultCount)
                .ToList();

            return new PagedResultDto<FileGetListOutputDto>(totalCount, items.Adapt<List<FileGetListOutputDto>>());
        }

        public async Task DeleteAsync(Guid id)
        {
            var file = await _repository.FindAsync(x => x.Id == id);
            if (file is null)
            {
                return;
            }

            var originalPath = file.GetQueryFileSavePath(false);
            if (!string.IsNullOrWhiteSpace(originalPath) && File.Exists(originalPath))
            {
                File.Delete(originalPath);
            }

            var thumbnailPath = file.GetQueryFileSavePath(true);
            if (!string.IsNullOrWhiteSpace(thumbnailPath) && File.Exists(thumbnailPath))
            {
                File.Delete(thumbnailPath);
            }

            await _repository.DeleteAsync(file);
        }
    }
}
