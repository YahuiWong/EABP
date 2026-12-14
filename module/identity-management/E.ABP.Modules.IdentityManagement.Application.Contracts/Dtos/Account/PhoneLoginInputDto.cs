namespace E.ABP.Framework.Rbac.Application.Contracts.Dtos.Account;

public class PhoneLoginInputDto
{
    public long Phone { get; set; }

    public string? Password { get; set; }

    public string? Code { get; set; }
}
