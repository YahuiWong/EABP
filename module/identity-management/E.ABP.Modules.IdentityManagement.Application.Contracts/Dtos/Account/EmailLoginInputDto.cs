namespace E.ABP.Framework.Rbac.Application.Contracts.Dtos.Account;

public class EmailLoginInputDto
{
    public string Email { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;
}
