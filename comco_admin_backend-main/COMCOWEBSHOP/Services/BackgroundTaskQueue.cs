using System;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;

namespace COMCOWEBSHOP.Services
{
    public class BackgroundTaskQueue : IBackgroundTaskQueue
    {
        private readonly Channel<Func<CancellationToken, Task>> _queue;

        public BackgroundTaskQueue()
        {
            _queue = Channel.CreateUnbounded<Func<CancellationToken, Task>>();
        }

        public void QueueBackgroundWorkItem(Func<CancellationToken, Task> workItem)
        {
            if (workItem == null)
                throw new ArgumentNullException(nameof(workItem));

            bool queued = _queue.Writer.TryWrite(workItem);
            if (queued)
            {
                Console.WriteLine($"[BackgroundTaskQueue] ✅ Task queued successfully");
            }
            else
            {
                Console.WriteLine($"[BackgroundTaskQueue] ❌ Failed to queue task - channel may be closed");
            }
        }

        public async Task<Func<CancellationToken, Task>> DequeueAsync(CancellationToken cancellationToken)
        {
            var workItem = await _queue.Reader.ReadAsync(cancellationToken);
            return workItem;
        }

    }
}
