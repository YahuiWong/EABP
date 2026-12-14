using E.ABP.Framework.Rbac.Application.Contracts.Dtos.LdapAd;

namespace E.ABP.Framework.Rbac.Application.Contracts.IServices;

public interface ILdapAdAuthenticationService
{
    Task<LdapAdAuthenticationResultDto?> TryAuthenticateAsync(
        string account,
        string password,
        CancellationToken cancellationToken = default);
}
