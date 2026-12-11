using Microsoft.Extensions.Diagnostics.HealthChecks;
using StackExchange.Redis;

namespace Adnc.Shared.WebApi.HealthChecks;

internal sealed class RedisHealthCheck(string connectionString) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            var connectTask = ConnectionMultiplexer.ConnectAsync(connectionString);
            ConnectionMultiplexer connection;
            try
            {
                connection = await connectTask.WaitAsync(cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                _ = DisposeWhenConnectedAsync(connectTask);
                throw;
            }

            using (connection)
            {
                await connection.GetDatabase().PingAsync().WaitAsync(cancellationToken);
                return HealthCheckResult.Healthy();
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            return new HealthCheckResult(context.Registration.FailureStatus, exception: exception);
        }
    }

    private static async Task DisposeWhenConnectedAsync(Task<ConnectionMultiplexer> connectTask)
    {
        try
        {
            using var connection = await connectTask;
        }
        catch (Exception exception)
        {
            System.Diagnostics.Trace.TraceError("Redis health-check connection failed after cancellation: {0}", exception);
        }
    }
}
