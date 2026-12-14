using E.ABP.Modules.GdprManagement.Domain.Entities;
using E.ABP.Modules.GdprManagement.Domain.Repositories;
using Volo.Abp.DependencyInjection;

namespace E.ABP.Modules.GdprManagement.Domain.Services;

/// <summary>
/// Orchestrates the GDPR export workflow: creates request, triggers export, stores result.
/// This is a domain-level orchestrator — actual file I/O is delegated.
/// </summary>
public class GdprExportService : ITransientDependency
{
    private readonly IPersonalDataRequestRepository _requestRepo;
    private readonly PersonalDataExporter _exporter;

    public GdprExportService(
        IPersonalDataRequestRepository requestRepo,
        PersonalDataExporter exporter)
    {
        _requestRepo = requestRepo;
        _exporter = exporter;
    }

    /// <summary>
    /// Starts the export process for a user. Creates a Pending request and triggers background processing.
    /// Returns the created request entity.
    /// </summary>
    public async Task<PersonalDataRequestEntity> StartExportAsync(Guid userId)
    {
        var request = PersonalDataRequestEntity.Create(
            Guid.NewGuid(),
            userId,
            DataRequestType.Export);

        await _requestRepo.InsertAsync(request);

        // Trigger background processing (caller should handle via Hangfire or similar)
        return request;
    }

    /// <summary>
    /// Executes the actual export: collects data, serializes to JSON.
    /// Called by the background worker.
    /// </summary>
    public async Task<string> ExecuteExportAsync(Guid requestId)
    {
        var request = await _requestRepo.GetByIdAsync(requestId);
        if (request == null)
            throw new InvalidOperationException($"Request {requestId} not found");

        request.MarkAsProcessing();
        await _requestRepo.UpdateAsync(request);

        var data = await _exporter.ExportPersonalDataAsync(request.UserId);
        var jsonContent = PersonalDataExporter.SerializeExport(data);

        return jsonContent;
    }

    public async Task MarkExportCompletedAsync(Guid requestId, string storageKey)
    {
        var request = await _requestRepo.GetByIdAsync(requestId);
        if (request == null)
            throw new InvalidOperationException($"Request {requestId} not found");

        request.MarkAsCompleted(storageKey);
        await _requestRepo.UpdateAsync(request);
    }

    /// <summary>
    /// Marks an export request as failed.
    /// </summary>
    public async Task MarkExportFailedAsync(Guid requestId, string errorDetail)
    {
        var request = await _requestRepo.GetByIdAsync(requestId);
        if (request != null)
        {
            request.MarkAsFailed(errorDetail);
            await _requestRepo.UpdateAsync(request);
        }
    }
}
