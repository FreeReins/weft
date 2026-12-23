namespace Weft.Contracts.Messages;

/// <summary>A workspace the signed-in person belongs to.</summary>
/// <param name="Id">The workspace's id.</param>
/// <param name="Name">The name shown in the app.</param>
/// <param name="Kind">Personal or team.</param>
/// <param name="Role">The signed-in person's role in it.</param>
/// <param name="CreatedAt">When it was made.</param>
public sealed record WorkspaceResponse(Guid Id, string Name, WorkspaceKind Kind, WorkspaceRole Role, DateTimeOffset CreatedAt);
