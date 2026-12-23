namespace Weft.Contracts.Messages;

/// <summary>What a member may do in a workspace. Each role can do everything the ones after it can.</summary>
public enum WorkspaceRole
{
    /// <summary>Can do anything, including deleting the workspace. A workspace always has at least one.</summary>
    Owner,

    /// <summary>Can manage members and every board.</summary>
    Admin,

    /// <summary>Can make boards and change the boards they can open.</summary>
    Member,

    /// <summary>Can open boards, and change nothing.</summary>
    Viewer,
}
