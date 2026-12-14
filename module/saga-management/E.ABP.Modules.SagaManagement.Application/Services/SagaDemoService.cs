using E.ABP.Modules.SagaManagement.Application.Contracts.Dtos;
using E.ABP.Modules.SagaManagement.Application.Contracts.IServices;
using E.ABP.Modules.SagaManagement.Domain.Models;
using E.ABP.Modules.SagaManagement.Domain.Repositories;
using E.ABP.Modules.SagaManagement.Domain.Shared.Enums;
using E.ABP.Modules.SagaManagement.Domain.Shared.Events;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp.Application.Services;

namespace E.ABP.Modules.SagaManagement.Application.Services;

public class SagaDemoService : ApplicationService, ISagaDemoService
{
    private readonly ISagaStateStore _stateStore;
    private readonly ISagaEventPublisher _eventPublisher;

    public SagaDemoService(
        ISagaStateStore stateStore,
        ISagaEventPublisher eventPublisher)
    {
        _stateStore = stateStore;
        _eventPublisher = eventPublisher;
    }

    [HttpPost]
    [AllowAnonymous]
    [Route("saga-demo/start")]
    public async Task<SagaStateDto> StartAsync(StartSagaInput input)
    {
        if (string.IsNullOrWhiteSpace(input.OrderNumber))
        {
            throw new UserFriendlyException("OrderNumber cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(input.ProductCode))
        {
            throw new UserFriendlyException("ProductCode cannot be empty.");
        }

        if (input.Quantity <= 0)
        {
            throw new UserFriendlyException("Quantity must be greater than 0.");
        }

        var saga = new SagaInstance
        {
            SagaId = Guid.NewGuid(),
            OrderNumber = input.OrderNumber.Trim(),
            ProductCode = input.ProductCode.Trim(),
            Quantity = input.Quantity,
            Status = SagaLifecycleStatus.Processing,
            CreationTime = DateTime.UtcNow,
            LastModificationTime = DateTime.UtcNow
        };

        saga.AddStep("SagaStarted", "Order saga started from E.ABP.");

        await _stateStore.UpsertAsync(saga);

        var eventData = new SagaOrderCreatedEto
        {
            SagaId = saga.SagaId,
            OrderNumber = saga.OrderNumber,
            ProductCode = saga.ProductCode,
            Quantity = saga.Quantity,
            ForceReject = input.ForceReject,
            CreationTime = DateTime.UtcNow
        };

        await _eventPublisher.PublishOrderCreatedAsync(eventData);

        saga.AddStep("OrderCreatedPublished", "Order created event has been published to Dapr pub/sub.");
        await _stateStore.UpsertAsync(saga);

        return MapToDto(saga);
    }

    [HttpGet]
    [AllowAnonymous]
    [Route("saga-demo/{sagaId:guid}")]
    public async Task<SagaStateDto?> GetAsync(Guid sagaId)
    {
        var state = await _stateStore.FindAsync(sagaId);
        return state is null ? null : MapToDto(state);
    }

    [HttpGet]
    [AllowAnonymous]
    [Route("saga-demo/latest")]
    public async Task<IReadOnlyList<SagaStateDto>> GetLatestAsync(int maxResultCount = 20)
    {
        var states = await _stateStore.GetLatestAsync(maxResultCount);
        return states.Select(MapToDto).ToList();
    }

    private static SagaStateDto MapToDto(SagaInstance state)
    {
        return new SagaStateDto
        {
            SagaId = state.SagaId,
            OrderNumber = state.OrderNumber,
            ProductCode = state.ProductCode,
            Quantity = state.Quantity,
            Status = state.Status,
            CreationTime = state.CreationTime,
            LastModificationTime = state.LastModificationTime,
            Steps = state.Steps
                .OrderBy(x => x.CreationTime)
                .Select(x => new SagaStepDto
                {
                    Name = x.Name,
                    Message = x.Message,
                    CreationTime = x.CreationTime
                })
                .ToList()
        };
    }
}
