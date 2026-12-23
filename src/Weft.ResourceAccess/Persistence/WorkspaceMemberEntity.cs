using Castaway;
using Weft.Contracts.Messages;
using Weft.ResourceAccess.Contracts.Messages;

namespace Weft.ResourceAccess.Persistence;

[MapsTo(typeof(WorkspaceMember))]
internal sealed class WorkspaceMemberEntity
{
    public Guid WorkspaceId { get; set; }

    public Guid UserId { get; set; }

    public WorkspaceRole Role { get; set; }

    public DateTimeOffset JoinedAt { get; set; }
}
