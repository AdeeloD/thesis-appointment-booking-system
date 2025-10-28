using BookingSystem.API.Services;

namespace BookingSystem.API.Services
{
    /// <summary>
    /// Background service that runs data retention cleanup tasks on a schedule
    /// </summary>
    public class DataRetentionHostedService : IHostedService, IDisposable
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<DataRetentionHostedService> _logger;
        private Timer? _timer;

        public DataRetentionHostedService(
            IServiceProvider serviceProvider,
            ILogger<DataRetentionHostedService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        public Task StartAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("Data Retention Hosted Service is starting");

            // Run cleanup daily at midnight (00:00)
            var now = DateTime.Now;
            var midnight = DateTime.Today.AddDays(1); // Next midnight
            var initialDelay = midnight - now;

            // Start timer with initial delay to midnight, then repeat every 24 hours
            _timer = new Timer(
                DoWork,
                null,
                initialDelay,
                TimeSpan.FromHours(24));

            return Task.CompletedTask;
        }

        private async void DoWork(object? state)
        {
            _logger.LogInformation("Data Retention cleanup task is starting at {Time}", DateTime.UtcNow);

            try
            {
                using (var scope = _serviceProvider.CreateScope())
                {
                    var dataRetentionService = scope.ServiceProvider.GetRequiredService<IDataRetentionService>();

                    // Run old data cleanup (2 year retention)
                    await dataRetentionService.CleanupOldDataAsync();

                    // Run expired export requests cleanup
                    await dataRetentionService.CleanupExpiredExportRequestsAsync();

                    _logger.LogInformation("Data Retention cleanup task completed successfully at {Time}", DateTime.UtcNow);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred during data retention cleanup at {Time}", DateTime.UtcNow);
            }
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("Data Retention Hosted Service is stopping");

            _timer?.Change(Timeout.Infinite, 0);

            return Task.CompletedTask;
        }

        public void Dispose()
        {
            _timer?.Dispose();
        }
    }
}
