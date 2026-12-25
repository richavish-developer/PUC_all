// Add this new class in your Services folder
using System.Collections.Concurrent;
using PUC_all.Models;

namespace PUC.Services
{
    public interface ISmsLogQueue
    {
        void QueueLog(SmsLog smsLog);
        Task ProcessQueueAsync();
    }

    public class SmsLogQueue : ISmsLogQueue
    {
        private readonly ConcurrentQueue<SmsLog> _logQueue = new ConcurrentQueue<SmsLog>();
        private readonly IServiceScopeFactory _scopeFactory;

        public SmsLogQueue(IServiceScopeFactory scopeFactory)
        {
            _scopeFactory = scopeFactory;
        }

        public void QueueLog(SmsLog smsLog)
        {
            _logQueue.Enqueue(smsLog);
        }

        public async Task ProcessQueueAsync()
        {
            using var scope = _scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            var batch = new List<SmsLog>();

            while (_logQueue.TryDequeue(out var log) && batch.Count < 50)
            {
                batch.Add(log);
            }

            if (batch.Count > 0)
            {
                try
                {
                    context.SmsLog.AddRange(batch);
                    await context.SaveChangesAsync();
                    System.Diagnostics.Debug.WriteLine($"✅ Saved batch of {batch.Count} SMS logs");
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"❌ Failed to save SMS log batch: {ex.Message}");

                    foreach (var log in batch)
                    {
                        _logQueue.Enqueue(log);
                    }
                }
            }
        }

        public int GetQueueCount() => _logQueue.Count;
    }
}
