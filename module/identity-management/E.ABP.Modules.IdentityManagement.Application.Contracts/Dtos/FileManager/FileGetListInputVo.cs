using Volo.Abp.Application.Dtos;

namespace E.ABP.Framework.Rbac.Application.Contracts.Dtos.FileManager;

public class FileGetListInputVo : PagedAndSortedResultRequestDto
{
    public string? Keyword { get; set; }
}
