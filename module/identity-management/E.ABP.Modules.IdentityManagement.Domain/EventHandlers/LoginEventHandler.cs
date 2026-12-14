using E.ABP.Framework.Rbac.Domain.Shared.Etos;
using E.ABP.Framework.Rbac.Domain.Entities;
using Microsoft.Extensions.Logging;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EventBus;
using Volo.Abp.Guids;

namespace E.ABP.Framework.Rbac.Domain.EventHandlers;

public class LoginEventHandler : ILocalEventHandler<LoginEventArgs>,
    ITransientDependency
{
    private readonly ILogger<LoginEventHandler> _logger;
    private readonly IRepository<SysLoginLogAggregateRoot, Guid> _loginLogRepository;
    private readonly IGuidGenerator _guidGenerator;

    public LoginEventHandler(
        ILogger<LoginEventHandler> logger,
        IRepository<SysLoginLogAggregateRoot, Guid> loginLogRepository,
        IGuidGenerator guidGenerator)
    {
        _logger = logger;
        _loginLogRepository = loginLogRepository;
        _guidGenerator = guidGenerator;
    }

    public async Task HandleEventAsync(LoginEventArgs eventData)
    {
        _logger.LogInformation($"用户【{eventData.UserId}:{eventData.Username}】登入系统");
        var loginLogEntity = SysLoginLogAggregateRoot.Create(
            _guidGenerator.Create(),
            eventData.UserId,
            eventData.Username,
            eventData.LoginLocation,
            eventData.LoginIp,
            eventData.Browser,
            eventData.Os,
            string.IsNullOrWhiteSpace(eventData.LogMsg) ? $"{eventData.Username}登录系统" : eventData.LogMsg,
            eventData.CreationTime == default ? DateTime.UtcNow : eventData.CreationTime);

        await _loginLogRepository.InsertAsync(loginLogEntity, autoSave: true);
    }
}
