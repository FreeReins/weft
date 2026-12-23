using Weft.ResourceAccess.Contracts.Messages;

namespace Weft.ResourceAccess.Contracts.Services;

/// <summary>Stored workspaces and who belongs to them.</summary>
public interface IWorkspaceAccess
{
    Task<Workspace?> FindWorkspaceAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>The workspaces with these ids; ids with no workspace are left out.</summary>
    Task<List<Workspace>> FindWorkspacesAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);

    Task SaveWorkspaceAsync(Workspace workspace, CancellationToken cancellationToken);

    /// <summary>Every workspace one person belongs to, with their role in it.</summary>
    Task<List<WorkspaceMember>> ListMembershipsAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Someone's membership of one workspace, or null when they don't belong to it.</summary>
    Task<WorkspaceMember?> FindMemberAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken);

    Task SaveMemberAsync(WorkspaceMember member, CancellationToken cancellationToken);
}
