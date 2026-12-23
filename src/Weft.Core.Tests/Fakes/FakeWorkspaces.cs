using Weft.ResourceAccess.Contracts.Messages;
using Weft.ResourceAccess.Contracts.Services;

namespace Weft.Core.Tests.Fakes;

internal sealed class FakeWorkspaces : IWorkspaceAccess
{
    public List<Workspace> Workspaces { get; } = [];

    public List<WorkspaceMember> Members { get; } = [];

    public Task<Workspace?> FindWorkspaceAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(Workspaces.FirstOrDefault(w => w.Id == id) is { } row ? Copies.Of(row) : null);

    public Task<List<Workspace>> FindWorkspacesAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken) =>
        Task.FromResult(Workspaces.Where(w => ids.Contains(w.Id)).Select(Copies.Of).ToList());

    public Task SaveWorkspaceAsync(Workspace workspace, CancellationToken cancellationToken)
    {
        Workspaces.RemoveAll(w => w.Id == workspace.Id);
        Workspaces.Add(Copies.Of(workspace));
        return Task.CompletedTask;
    }

    public Task<List<WorkspaceMember>> ListMembershipsAsync(Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult(Members.Where(m => m.UserId == userId).Select(Copies.Of).ToList());

    public Task<WorkspaceMember?> FindMemberAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult(Members.FirstOrDefault(m => m.WorkspaceId == workspaceId && m.UserId == userId) is { } row ? Copies.Of(row) : null);

    public Task SaveMemberAsync(WorkspaceMember member, CancellationToken cancellationToken)
    {
        Members.RemoveAll(m => m.WorkspaceId == member.WorkspaceId && m.UserId == member.UserId);
        Members.Add(Copies.Of(member));
        return Task.CompletedTask;
    }
}
