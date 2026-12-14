using Volo.Abp.Application.Dtos;

namespace E.ABP.Modules.LanguageManagement.Application.Contracts.Dtos;

public class LanguageTextDto : EntityDto<Guid>
{
    public string Resource { get; set; } = "Default";

    public string Culture { get; set; } = "en";

    public string Key { get; set; } = string.Empty;

    public string Value { get; set; } = string.Empty;

    public DateTime LastModificationTime { get; set; }
}
