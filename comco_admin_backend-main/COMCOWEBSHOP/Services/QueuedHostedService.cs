using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace COMCOWEBSHOP.Services
{
    public class QueuedHostedService : BackgroundService
    {
        private readonly IBackgroundTaskQueue _taskQueue;
        private readonly ILogger<QueuedHostedService> _logger;

        public QueuedHostedService(IBackgroundTaskQueue taskQueue, ILogger<QueuedHostedService> logger)
        {
            _taskQueue = taskQueue;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("🚀 Background queue service started and waiting for tasks...");
            Console.WriteLine("🚀 Background queue service started and waiting for tasks...");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    _logger.LogInformation("⏳ Waiting for background task...");
                    var workItem = await _taskQueue.DequeueAsync(stoppingToken);
                    
                    _logger.LogInformation("📧 Background task dequeued, executing...");
                    Console.WriteLine("📧 Background task dequeued, executing...");

                    try
                    {
                        await workItem(stoppingToken);
                        _logger.LogInformation("✅ Background task completed successfully");
                        Console.WriteLine("✅ Background task completed successfully");
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "❌ Background task failed: {ErrorMessage}", ex.Message);
                        Console.WriteLine($"❌ Background task failed: {ex}");
                        Console.WriteLine($"❌ StackTrace: {ex.StackTrace}");
                    }
                }
                catch (OperationCanceledException)
                {
                    // Expected when stopping
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "❌ Error in background queue service: {ErrorMessage}", ex.Message);
                    Console.WriteLine($"❌ Error in background queue service: {ex}");
                }
            }

            _logger.LogInformation("🛑 Background queue service stopping.");
            Console.WriteLine("🛑 Background queue service stopping.");
        }
    }
}
