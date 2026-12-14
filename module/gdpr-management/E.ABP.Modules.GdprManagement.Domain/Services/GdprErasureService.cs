using E.ABP.Modules.GdprManagement.Domain.Entities;
using E.ABP.Modules.GdprManagement.Domain.Repositories;
using Volo.Abp.DependencyInjection;

namespace E.ABP.Modules.GdprManagement.Domain.Services;

/// <summary>
/// Orchestrates the GDPR erasure workflow: creates request, triggers anonymization.
/// </summary>
public class GdprErasureService : ITransientDependency
{
    private readonly IPersonalDataRequestRepository _requestRepo;
    private readonly PersonalDataEraser _eraser;

    public GdprErasureService(
        IPersonalDataRequestRepository requestRepo,
        PersonalDataEraser eraser)
    {
        _requestRepo = requestRepo;
        _eraser = eraser;
    }

    /// <summary>
    /// Starts the erasure process for a user. Creates a Pending request.
    /// </summary>
    public async Task<PersonalDataRequestEntity> StartErasureAsync(Guid userId)
    {
        var request = PersonalDataRequestEntity.Create(
            Guid.NewGuid(),
            userId,
            DataRequestType.Erasure);

        await _requestRepo.InsertAsync(request);

        return request;
    }

    /// <summary>
    /// Executes the actual erasure: anonymizes all PII across tables.
    /// Called by the background worker.
    /// </summary>
    public async Task ExecuteErasureAsync(Guid requestId)
    {
        var request = await _requestRepo.GetByIdAsync(requestId);
        if (request == null)
            throw new InvalidOperationException($"Request {requestId} not found");

        request.MarkAsProcessing();
        await _requestRepo.UpdateAsync(request);

        await _eraser.ErasePersonalDataAsync(request.UserId);

        request = await _requestRepo.GetByIdAsync(requestId);
        if (request == null)
            throw new InvalidOperationException($"Request {requestId} not found after erasure processing");

        request.MarkAsCompleted();
        await _requestRepo.UpdateAsync(request);
    }

    /// <summary>
    /// Marks an erasure request as failed.
    /// </summary>
    public async Task MarkErasureFailedAsync(Guid requestId, string errorDetail)
    {
        var request = await _requestRepo.GetByIdAsync(requestId);
        if (request != null)
        {
            request.MarkAsFailed(errorDetail);
            await _requestRepo.UpdateAsync(request);
        }
    }
}
