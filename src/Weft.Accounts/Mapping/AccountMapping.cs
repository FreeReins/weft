using Weft.Contracts.Messages;
using Weft.ResourceAccess.Contracts.Messages;

namespace Weft.Accounts.Mapping;

/// <summary>Turns accounts, sessions and workspaces into responses.</summary>
internal static class AccountMapping
{
    public static UserResponse ToResponse(this UserAccount user) =>
        new(user.Id, user.Username, user.DisplayName, user.IsAdmin, user.CreatedAt, user.LockedUntil);

    public static SessionInfo ToSession(this UserAccount user) => new(user.Id, user.Username, user.IsAdmin, user.SessionVersion);

    public static AccountSession ToAccountSession(this UserAccount user) => new(user.ToResponse(), user.ToSession());

    public static WorkspaceResponse ToResponse(this Workspace workspace, WorkspaceRole role) =>
        new(workspace.Id, workspace.Name, workspace.Kind, role, workspace.CreatedAt);
}
