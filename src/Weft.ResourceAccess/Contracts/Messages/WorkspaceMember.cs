using Weft.Contracts.Messages;

namespace Weft.ResourceAccess.Contracts.Messages;

/// <summary>Someone's place in a workspace, and what they may do there.</summary>
public sealed class WorkspaceMember
{
    public Guid WorkspaceId { get; set; }

    public Guid UserId { get; set; }

    public WorkspaceRole Role { get; set; }

    public DateTimeOffset JoinedAt { get; set; }
}
