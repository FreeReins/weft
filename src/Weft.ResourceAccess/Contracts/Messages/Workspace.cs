using Weft.Contracts.Messages;

namespace Weft.ResourceAccess.Contracts.Messages;

/// <summary>A home for boards: one person's own, or a team's.</summary>
public sealed class Workspace
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public string Name { get; set; } = string.Empty;

    public WorkspaceKind Kind { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
