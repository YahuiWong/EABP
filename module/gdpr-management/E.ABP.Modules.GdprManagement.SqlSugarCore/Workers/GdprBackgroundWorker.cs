using E.ABP.Modules.GdprManagement.Domain.Entities;
using E.ABP.Modules.GdprManagement.Domain.Repositories;
using E.ABP.Modules.GdprManagement.Domain.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp.DependencyInjection;

namespace E.ABP.Modules.GdprManagement.SqlSugarCore.Workers;

/// <summary>
/// Background worker that processes pending GDPR export and erasure requests.
/// Polls the database at a configurable interval for requests in Processing status.
/// </summary>
public class GdprBackgroundWorker : BackgroundService, ITransientDependency
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<GdprBackgroundWorker> _logger;
    private readonly GdprWorkerOptions _options;

    public GdprBackgroundWorker(
        IServiceProvider serviceProvider,
        ILogger<GdprBackgroundWorker> logger,
        IOptions<GdprWorkerOptions> options)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
        _options = options.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("GDPR Background Worker started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessPendingRequestsAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "GDPR Background Worker error during processing cycle");
            }

            await Task.Delay(_options.PollIntervalMs, stoppingToken);
        }

        _logger.LogInformation("GDPR Background Worker stopped.");
    }

    private async Task ProcessPendingRequestsAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var requestRepo = scope.ServiceProvider.GetRequiredService<IPersonalDataRequestRepository>();
        var exportService = scope.ServiceProvider.GetRequiredService<GdprExportService>();
        var erasureService = scope.ServiceProvider.GetRequiredService<GdprErasureService>();

        // Process both newly submitted Pending requests and interrupted Processing requests.
        var processingRequests = await requestRepo._DbQueryable
            .Where(r => r.Status == RequestStatus.Pending || r.Status == RequestStatus.Processing)
            .ToListAsync(cancellationToken);

        foreach (var request in processingRequests)
        {
            if (cancellationToken.IsCancellationRequested)
                break;

            try
            {
                if (request.RequestType == DataRequestType.Export)
                {
                    // For exports: generate JSON content, upload to storage, mark completed with storage key
                    var jsonContent = await exportService.ExecuteExportAsync(request.Id);

                    // v1: persist export to a local temp file and store a short file key in the request.
                    var exportDirectory = Path.Combine(Path.GetTempPath(), "eabp-gdpr-exports");
                    Directory.CreateDirectory(exportDirectory);
                    var exportPath = Path.Combine(exportDirectory, $"{request.Id}.json");
                    await File.WriteAllTextAsync(exportPath, jsonContent, cancellationToken);

                    await exportService.MarkExportCompletedAsync(request.Id, $"file:{exportPath}");

                    _logger.LogInformation("Export request {RequestId} completed for user {UserId}", request.Id, request.UserId);
                }
                else if (request.RequestType == DataRequestType.Erasure)
                {
                    await erasureService.ExecuteErasureAsync(request.Id);
                    _logger.LogInformation("Erasure request {RequestId} completed for user {UserId}", request.Id, request.UserId);
                }
            }
            catch (Exception ex)
            {
                if (request.RequestType == DataRequestType.Export)
                {
                    await exportService.MarkExportFailedAsync(request.Id, ex.Message);
                }
                else
                {
                    await erasureService.MarkErasureFailedAsync(request.Id, ex.Message);
                }

                _logger.LogError(ex, "Error processing request {RequestId} of type {RequestType}", request.Id, request.RequestType);
            }
        }
    }
}

/// <summary>
/// Configuration options for the GDPR background worker.
/// </summary>
public class GdprWorkerOptions
{
    /// <summary>
    /// Polling interval in milliseconds. Default: 30 seconds.
    /// </summary>
    public int PollIntervalMs { get; set; } = 30_000;
}
