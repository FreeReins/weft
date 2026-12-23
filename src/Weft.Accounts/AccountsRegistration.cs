using Microsoft.Extensions.DependencyInjection;

namespace Weft.Accounts;

/// <summary>Wires up the accounts manager and the engines behind it. Empty until M1 adds sign-in.</summary>
public static class AccountsRegistration
{
    public static IServiceCollection AddAccounts(this IServiceCollection services) => services;
}
