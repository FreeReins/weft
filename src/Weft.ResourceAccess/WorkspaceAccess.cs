using Microsoft.EntityFrameworkCore;
using Weft.ResourceAccess.Contracts.Messages;
using Weft.ResourceAccess.Contracts.Services;
using Weft.ResourceAccess.Persistence;

namespace Weft.ResourceAccess;

/// <inheritdoc cref="IWorkspaceAccess"/>
internal sealed class WorkspaceAccess(WeftDbContext db) : IWorkspaceAccess
{
    public async Task<Workspace?> FindWorkspaceAsync(Guid id, CancellationToken cancellationToken) =>
        (await db.Workspaces.FindAsync([id], cancellationToken))?.ToContract();

    public async Task<List<Workspace>> FindWorkspacesAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken)
    {
        // An array, so the query sends one array parameter whatever collection the caller passed (such as a dictionary's keys).
        var wanted = ids.ToArray();
        return (await db.Workspaces.AsNoTracking().Where(workspace => wanted.Contains(workspace.Id)).ToListAsync(cancellationToken)).ToContractList();
    }

    public async Task SaveWorkspaceAsync(Workspace workspace, CancellationToken cancellationToken)
    {
        var tracked = await db.Workspaces.FindAsync([workspace.Id], cancellationToken);
        if (tracked is not null)
        {
            workspace.ToEntity(tracked);
        }
        else
        {
            db.Workspaces.Add(workspace.ToEntity());
        }
    }

    public async Task<List<WorkspaceMember>> ListMembershipsAsync(Guid userId, CancellationToken cancellationToken) =>
        (await db.WorkspaceMembers.AsNoTracking().Where(member => member.UserId == userId).ToListAsync(cancellationToken)).ToContractList();

    public async Task<WorkspaceMember?> FindMemberAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken) =>
        (await db.WorkspaceMembers.FindAsync([workspaceId, userId], cancellationToken))?.ToContract();

    public async Task SaveMemberAsync(WorkspaceMember member, CancellationToken cancellationToken)
    {
        var tracked = await db.WorkspaceMembers.FindAsync([member.WorkspaceId, member.UserId], cancellationToken);
        if (tracked is not null)
        {
            member.ToEntity(tracked);
        }
        else
        {
            db.WorkspaceMembers.Add(member.ToEntity());
        }
    }
}
