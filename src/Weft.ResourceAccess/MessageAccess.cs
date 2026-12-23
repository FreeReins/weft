using Weft.ResourceAccess.Contracts.Services;
using Weft.ResourceAccess.Persistence;
using Wolverine;
using Wolverine.EntityFrameworkCore;

namespace Weft.ResourceAccess;

/// <summary>
/// Saves the database changes and sends the queued messages together, through Wolverine's EF Core outbox: the
/// messages are written to the database in the same transaction and sent once it commits.
/// </summary>
internal sealed class MessageAccess(IDbContextOutbox<WeftDbContext> outbox) : IMessageAccess
{
    public Task PublishAsync(object message) => outbox.PublishAsync(message).AsTask();

    public Task ScheduleAsync(object message, DateTimeOffset at) => outbox.ScheduleAsync(message, at).AsTask();

    public Task CommitAsync(CancellationToken cancellationToken) => outbox.SaveChangesAndFlushMessagesAsync(cancellationToken);
}
