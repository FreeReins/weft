namespace Weft.Contracts;

/// <summary>
/// The durable local queues the message handlers run on, set on each handler with
/// <c>[StickyHandler(MessageQueues.…)]</c> and configured in <c>CoreRegistration</c>. A queue groups the
/// handlers that must not run at the same time as each other, or that call the same outside service.
/// </summary>
public static class MessageQueues
{
    /// <summary>The scheduled jobs, backups and settings that apply to the running server: one at a time.</summary>
    public const string Maintenance = "maintenance";

    /// <summary>
    /// Tells open pages what changed. Kept in memory only: a page that misses a nudge loads everything again when it
    /// reconnects, so these messages are not worth storing.
    /// </summary>
    public const string Live = "live";
}
