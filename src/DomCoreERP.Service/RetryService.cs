using DomCoreERP.Core.Exception;
using DomCoreERP.Core.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DomCoreERP.Service;

public class RetryService : IRetryService
{
    private readonly ILogger<RetryService> _logger;

    public RetryService(ILogger<RetryService> logger) => _logger = logger;

    public async Task<T> ExecuteOnConflictAsync<T>(
        Func<Task<T>> operation,
        int maxAttempts = 5,
        int baseDelayMs = 50)
    {
        for (int attempt = 1; attempt <= maxAttempts; attempt++)
        {
            try
            {
                return await operation();
            }
            catch (DbUpdateConcurrencyException ex) when (attempt < maxAttempts)
            {
                int exponentialCeiling = baseDelayMs * ((1 << Math.Min(attempt, 10)) - 1);
                int cappedCeiling = Math.Min(exponentialCeiling, 5000);
                int delay = Random.Shared.Next(baseDelayMs / 2, cappedCeiling + 1);

                _logger.LogWarning(
                    ex,
                    "Concurrency conflict on attempt {Attempt}/{MaxAttempts}. Retrying in {DelayMs}ms.",
                    attempt, maxAttempts, delay);

                await Task.Delay(delay);
            }
            catch (DbUpdateConcurrencyException ex)
            {
                _logger.LogError(
                    ex,
                    "Concurrency conflict persisted after {MaxAttempts} attempts. Giving up.",
                    maxAttempts);

                throw new ApiException(
                    "The system is busy. Please try again in a moment.", 503);
            }
        }

        throw new InvalidOperationException("unreachable");
    }
}