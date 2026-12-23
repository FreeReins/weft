using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Weft.Contracts.Messages;
using Weft.Contracts.Services;
using Wolverine.Http;

namespace Weft.Api.Endpoints;

/// <summary>The workspaces the signed-in person belongs to.</summary>
public static class WorkspaceEndpoints
{
    /// <summary>Your workspaces: your personal one first, then teams by name, each with your role in it.</summary>
    [WolverineGet("/api/workspaces")]
    public static Task<IReadOnlyList<WorkspaceResponse>> List(
        ClaimsPrincipal principal, [FromServices] IAccountManager accounts, CancellationToken cancellationToken) =>
        accounts.ListWorkspacesAsync(Sessions.RequireUserId(principal), cancellationToken);
}
