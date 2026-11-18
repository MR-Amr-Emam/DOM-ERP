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
        int baseDelayMs = 50,
        Func<Exception, bool>? additionalRetryCondition = null)
    {
        for (int attempt = 1; attempt <= maxAttempts; attempt++)
        {
            try
            {
                return await operation();
            }
            catch (Exception ex) when (ShouldRetry(ex, additionalRetryCondition) && attempt < maxAttempts)
            {
                int exponentialCeiling = baseDelayMs * ((1 << Math.Min(attempt, 10)) - 1);
                int cappedCeiling = Math.Min(exponentialCeiling, 5000);
                int delay = Random.Shared.Next(baseDelayMs / 2, cappedCeiling + 1);

                _logger.LogWarning(
                    ex,
                    "Database conflict on attempt {Attempt}/{MaxAttempts}. Retrying in {DelayMs}ms.",
                    attempt, maxAttempts, delay);

                await Task.Delay(delay);
            }
            catch (Exception ex) when (ShouldRetry(ex, additionalRetryCondition))
            {
                _logger.LogError(
                    ex,
                    "Database conflict persisted after {MaxAttempts} attempts. Giving up.",
                    maxAttempts);

                throw new ApiException(
                    "The system is busy. Please try again in a moment.", 503);
            }
        }

        throw new InvalidOperationException("unreachable");
    }

    /// <summary>
    /// Override in derived classes to add custom retryable exception types (e.g., deadlocks, timeouts).
    /// </summary>
    protected virtual bool IsTransientConflict(Exception ex)
    {
        // 1. Optimistic concurrency conflict (RowVersion mismatch)
        if (ex is DbUpdateConcurrencyException)
            return true;

        // 2. Unique constraint / duplicate key violation
        if (ex is DbUpdateException dbEx && dbEx.InnerException is { } inner)
        {
            if (inner is Microsoft.Data.SqlClient.SqlException { Number: 2601 or 2627 }) return true;
            // if (inner is Npgsql.PostgresException { SqlState: "23505" }) return true;
            // if (inner is Microsoft.Data.Sqlite.SqliteException { SqliteErrorCode: 19 }) return true;

            // Provider-agnostic fallback (works across SQL Server, PostgreSQL, MySQL, SQLite)
            var msg = inner.Message;
            return msg.Contains("UNIQUE", StringComparison.OrdinalIgnoreCase)
                || msg.Contains("duplicate key", StringComparison.OrdinalIgnoreCase)
                || msg.Contains("duplicate entry", StringComparison.OrdinalIgnoreCase)
                || msg.Contains("23505", StringComparison.Ordinal);
        }

        return false;
    }

    private bool ShouldRetry(Exception ex, Func<Exception, bool>? additionalCondition)
    {
        return IsTransientConflict(ex) || (additionalCondition?.Invoke(ex) ?? false);
    }
}