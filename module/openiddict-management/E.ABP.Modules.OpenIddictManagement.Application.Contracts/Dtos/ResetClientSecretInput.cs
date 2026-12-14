namespace E.ABP.Modules.OpenIddictManagement.Application.Contracts.Dtos;

public class ResetClientSecretInput
{
    public Guid ClientId { get; set; }

    public int SecretLength { get; set; } = 32;
}
