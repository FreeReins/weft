using Microsoft.Extensions.DependencyInjection;
using Weft.Accounts.Engines;
using Weft.Accounts.Managers;
using Weft.Contracts.Services;

namespace Weft.Accounts;

/// <summary>Wires up <see cref="IAccountManager"/> and the engines behind it.</summary>
public static class AccountsRegistration
{
    public static IServiceCollection AddAccounts(this IServiceCollection services)
    {
        services.AddSingleton<SecurityEngine>();
        // Reads through the accessors, so it lives per request.
        services.AddScoped<AccountValidationEngine>();

        // One per request or message, sharing one database transaction.
        services.AddScoped<IAccountManager, AccountManager>();
        return services;
    }
}
