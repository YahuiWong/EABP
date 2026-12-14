namespace E.ABP.Modules.OpenIddictManagement.Application.Contracts.Dtos;

public class OpenIddictScopeDto
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public string? Description { get; set; }

    public List<string> Resources { get; set; } = [];

    public bool IsEnabled { get; set; }

    public DateTime LastModificationTime { get; set; }
}
