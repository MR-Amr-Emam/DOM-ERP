namespace DomCoreERP.Core.Services;

public interface IRetryService
{
    Task<T> ExecuteOnConflictAsync<T>(
        Func<Task<T>> operation,
        int maxAttempts = 5,
        int baseDelayMs = 50);
}