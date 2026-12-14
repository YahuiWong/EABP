using Microsoft.AspNetCore.Http;
using Volo.Abp.DependencyInjection;
using E.ABP.Framework.Core.Extensions;
using E.ABP.Framework.Rbac.Domain.Shared.Consts;
using E.ABP.Framework.Rbac.Domain.Authorization.Engines;

namespace E.ABP.Framework.Rbac.Domain.Authorization
{
    public class DefaultPermissionHandler : IPermissionHandler, ITransientDependency
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IRbacAuthorizationEngineResolver _engineResolver;

        public DefaultPermissionHandler(
            IHttpContextAccessor httpContextAccessor,
            IRbacAuthorizationEngineResolver engineResolver)
        {
            _httpContextAccessor = httpContextAccessor;
            _engineResolver = engineResolver;
        }

        public bool IsPass(string permission)
        {
            var permissions = _httpContextAccessor.HttpContext?
                                  .GetUserPermissions(TokenTypeConst.Permission) ??
                              [];
            var engine = _engineResolver.Resolve();
            return engine.IsGranted(permission, permissions);
        }
    }
}
