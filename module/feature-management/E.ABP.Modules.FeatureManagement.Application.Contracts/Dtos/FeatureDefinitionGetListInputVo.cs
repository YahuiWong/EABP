using Volo.Abp.Application.Dtos;

namespace E.ABP.Modules.FeatureManagement.Application.Contracts.Dtos;

public class FeatureDefinitionGetListInputVo : PagedAndSortedResultRequestDto
{
    public string? Key { get; set; }

    public string? Name { get; set; }
}
