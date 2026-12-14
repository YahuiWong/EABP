namespace E.ABP.Framework.Rbac.Application.Contracts.Dtos.ClaimType;

public class ClaimTypeCreateInput
{
    public string ClaimType { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public string? Description { get; set; }

    public bool IsRequired { get; set; }

    public bool State { get; set; } = true;

    public int OrderNum { get; set; }
}
