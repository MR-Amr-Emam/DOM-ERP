namespace DomCoreERP.Core.Services;
using System;
public interface IRetryService
{
    Task<T> ExecuteOnConflictAsync<T>(
        Func<Task<T>> operation,
        int maxAttempts = 5,
        int baseDelayMs = 50,
        Func<Exception, bool>? additionalRetryCondition = null);
}