using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Weft.Contracts.Messages;
using Weft.Contracts.Services;
using Wolverine.Http;

namespace Weft.Api.Endpoints;

/// <summary>First-run setup, signing in and out, and passwords.</summary>
public static class AccountEndpoints
{
    /// <summary>Tells the page whether to show setup, the sign-in form or the app.</summary>
    [AllowAnonymous]
    [WolverineGet("/api/session")]
    public static Task<SessionResponse> GetSession(ClaimsPrincipal principal, [FromServices] IAccountManager accounts, CancellationToken cancellationToken) =>
        accounts.DescribeSessionAsync(Sessions.UserId(principal), cancellationToken);

    /// <summary>Creates the first account as an admin, with its personal workspace, and signs it in.</summary>
    [AllowAnonymous]
    [WolverinePost("/api/setup/account")]
    public static async Task<UserResponse> CreateFirstAccount(
        NewAccount request, HttpContext http, [FromServices] IAccountManager accounts, CancellationToken cancellationToken) =>
        await StartSessionAsync(http, await accounts.CreateFirstAdminAsync(request, cancellationToken));

    /// <summary>
    /// Signs in. Too many wrong passwords in a row lock the account for a while, except on devices that signed in to it
    /// before. One address can try 10 times a minute.
    /// </summary>
    [AllowAnonymous]
    [WolverinePost("/api/account/sign-in")]
    public static async Task<UserResponse> SignIn(
        SignInRequest request, HttpContext http, [FromServices] IAccountManager accounts, CancellationToken cancellationToken) =>
        await StartSessionAsync(http, await accounts.SignInAsync(request, KnownDevices.Read(http), cancellationToken));

    [AllowAnonymous]
    [WolverinePost("/api/account/sign-out")]
    public static Task SignOut(HttpContext http) => Sessions.SignOutAsync(http);

    /// <summary>Changes your own password. Other devices are signed out; this one stays signed in.</summary>
    [WolverinePost("/api/account/password")]
    public static async Task<UserResponse> ChangePassword(
        ChangePasswordRequest request,
        HttpContext http,
        ClaimsPrincipal principal,
        [FromServices] IAccountManager accounts,
        CancellationToken cancellationToken) =>
        await StartSessionAsync(http, await accounts.ChangePasswordAsync(Sessions.RequireUserId(principal), request, cancellationToken));

    /// <summary>Signs you out on every device, apart from this one, which gets a new session.</summary>
    [WolverinePost("/api/account/sign-out-everywhere")]
    public static async Task<UserResponse> SignOutEverywhere(
        HttpContext http, ClaimsPrincipal principal, [FromServices] IAccountManager accounts, CancellationToken cancellationToken) =>
        await StartSessionAsync(http, await accounts.SignOutEverywhereAsync(Sessions.RequireUserId(principal), cancellationToken));

    private static async Task<UserResponse> StartSessionAsync(HttpContext http, AccountSession account)
    {
        await Sessions.SignInAsync(http, account.Session);
        KnownDevices.Remember(http, account.Session);
        return account.User;
    }
}
