using DomCoreERP.Core;
using DomCoreERP.Core.Entities;
using DomCoreERP.Core.Services;


namespace DomCoreERP.Service;
public class ActivityLogger : IActivityLogger
{
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public ActivityLogger(IUnitOfWork uow, ICurrentUserService currentUser)
    {
        _uow = uow;
        _currentUser = currentUser;
    }

    public void Log(
        string action,
        string entityType,
        Guid? entityId,
        string? description,
        Guid? companyId = null,
        Guid? actorUserId = null,
        string? actorRole = null)

    {
        // Allow explicit override (e.g., login failures where we know the target user
        // but the caller is unauthenticated)
        var actor = actorUserId ?? _currentUser.UserId;
        if (actor is null)
            return;   // nothing to log — anonymous action we can't attribute

        _uow.Repository<ActivityLog>().Add(new ActivityLog
        {
            Id = Guid.NewGuid(),
            ActorUserId = actor.Value,
            ActorRole = actorRole ?? _currentUser.Role ?? "System",  
            CompanyId = companyId ?? _currentUser.ResolvedCompanyId,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            Description = description,
            Timestamp = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow,
        });
    }
}