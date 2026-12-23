namespace Weft.Contracts.Messages;

/// <summary>Whose a workspace is.</summary>
public enum WorkspaceKind
{
    /// <summary>One person's own boards. Every account has exactly one, made with it.</summary>
    Personal,

    /// <summary>Boards a group of people share.</summary>
    Team,
}
