using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;

namespace E.ABP.Framework.Rbac.Application.Contracts.Dtos.FileManager
{
    public class FileGetListOutputDto : EntityDto<Guid>
    {
        public string FileName { get; set; } = string.Empty;

        public decimal FileSize { get; set; }

        public DateTime CreationTime { get; set; }

        public string FilePath => $"/api/app/file/{this.Id}";
    }
}
