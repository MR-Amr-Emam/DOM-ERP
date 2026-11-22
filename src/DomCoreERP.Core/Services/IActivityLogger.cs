
namespace DomCoreERP.Core.Services;

public interface IActivityLogger
{
    /// <summary>
    /// Queues an activity log entry. Does NOT save — caller must call
    /// _uow.CompleteAsync() to persist it with the mutation.
    /// </summary>
    void Log(
        string action,
        string entityType,
        Guid? entityId,
        string? description,
        Guid? companyId = null,
        Guid? actorUserId = null,
        string? actorRole = null);
}