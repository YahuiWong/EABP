namespace E.ABP.Framework.Rbac.Application.Contracts.Dtos.Resource;

public class RbacResourceActionGetListOutputDto
{
    public string ActionCode { get; set; } = string.Empty;

    public string? DisplayName { get; set; }
}

public class RbacResourceGetListOutputDto
{
    public string ResourceCode { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public string? Description { get; set; }

    public List<RbacResourceActionGetListOutputDto> Actions { get; set; } = [];
}
