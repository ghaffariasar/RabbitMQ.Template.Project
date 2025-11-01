using Polly;
using Polly.Retry;

namespace Topic.Sample.Project.Utils
{
    public static class PollyPolicies
    {
        public static AsyncRetryPolicy GetRetryPolicy() =>
            
            Policy
                .Handle<Exception>()
                .WaitAndRetryAsync(
                    retryCount: 3,
                    sleepDurationProvider: attempt => TimeSpan.FromSeconds(Math.Pow(2, attempt)),
                    onRetry: (ex, ts) => Console.WriteLine($"⚠️ Retrying after error: {ex.Message}")
                );


    }
}
