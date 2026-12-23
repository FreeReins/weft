using Castaway;
using Weft.Contracts.Messages;
using Weft.ResourceAccess.Contracts.Messages;

namespace Weft.ResourceAccess.Persistence;

[MapsTo(typeof(Workspace))]
internal sealed class WorkspaceEntity
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public WorkspaceKind Kind { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
