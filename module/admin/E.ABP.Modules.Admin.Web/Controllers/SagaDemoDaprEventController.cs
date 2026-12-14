using Dapr;
using E.ABP.Modules.SagaManagement.Application.Services;
using E.ABP.Modules.SagaManagement.Domain.Shared;
using E.ABP.Modules.SagaManagement.Domain.Shared.Events;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace E.ABP.Modules.Admin.Web.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/app/saga-demo/dapr")]
public class SagaDemoDaprEventController : ControllerBase
{
    private static readonly JsonSerializerOptions JsonSerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly ISagaOrchestrator _sagaOrchestrator;

    public SagaDemoDaprEventController(ISagaOrchestrator sagaOrchestrator)
    {
        _sagaOrchestrator = sagaOrchestrator;
    }

    [HttpPost("inventory-reserved")]
    [Topic(SagaTopics.DefaultPubSub, SagaTopics.InventoryReserved)]
    public async Task<IActionResult> HandleInventoryReservedAsync([FromBody] JsonElement payload, CancellationToken cancellationToken)
    {
        var eventData = DeserializeEvent<SagaInventoryReservedEto>(payload);
        await _sagaOrchestrator.HandleInventoryReservedAsync(eventData, cancellationToken);
        return Ok(new { status = "SUCCESS" });
    }

    [HttpPost("inventory-rejected")]
    [Topic(SagaTopics.DefaultPubSub, SagaTopics.InventoryRejected)]
    public async Task<IActionResult> HandleInventoryRejectedAsync([FromBody] JsonElement payload, CancellationToken cancellationToken)
    {
        var eventData = DeserializeEvent<SagaInventoryRejectedEto>(payload);
        await _sagaOrchestrator.HandleInventoryRejectedAsync(eventData, cancellationToken);
        return Ok(new { status = "SUCCESS" });
    }

    [HttpPost("inventory-compensated")]
    [Topic(SagaTopics.DefaultPubSub, SagaTopics.InventoryCompensated)]
    public async Task<IActionResult> HandleInventoryCompensatedAsync([FromBody] JsonElement payload, CancellationToken cancellationToken)
    {
        var eventData = DeserializeEvent<SagaInventoryCompensatedEto>(payload);
        await _sagaOrchestrator.HandleInventoryCompensatedAsync(eventData, cancellationToken);
        return Ok(new { status = "SUCCESS" });
    }

    private static TEvent DeserializeEvent<TEvent>(JsonElement payload)
    {
        var target = payload;
        if (payload.ValueKind == JsonValueKind.Object &&
            payload.TryGetProperty("data", out var dataProperty))
        {
            target = dataProperty;
        }

        string jsonText;
        if (target.ValueKind == JsonValueKind.String)
        {
            jsonText = target.GetString() ?? string.Empty;
        }
        else
        {
            jsonText = target.GetRawText();
        }

        var eventData = JsonSerializer.Deserialize<TEvent>(jsonText, JsonSerializerOptions);
        if (eventData is null)
        {
            throw new UserFriendlyException($"Unable to deserialize Dapr event payload as {typeof(TEvent).Name}.");
        }

        return eventData;
    }
}
