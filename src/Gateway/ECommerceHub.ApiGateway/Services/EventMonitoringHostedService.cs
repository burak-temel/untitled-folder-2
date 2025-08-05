namespace ECommerceHub.ApiGateway.Services;

public class EventMonitoringHostedService : IHostedService
{
    private readonly IEventMonitoringService _eventMonitoringService;
    private readonly ILogger<EventMonitoringHostedService> _logger;

    public EventMonitoringHostedService(IEventMonitoringService eventMonitoringService, ILogger<EventMonitoringHostedService> logger)
    {
        _eventMonitoringService = eventMonitoringService;
        _logger = logger;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Starting event monitoring hosted service");
        _eventMonitoringService.StartMonitoring();
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Stopping event monitoring hosted service");
        _eventMonitoringService.StopMonitoring();
        return Task.CompletedTask;
    }
}