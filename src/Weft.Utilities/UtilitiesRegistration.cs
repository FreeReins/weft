using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Weft.Utilities;

/// <summary>Wires up the utilities that hold no settings. Weft.Core adds the ones read from settings.</summary>
public static class UtilitiesRegistration
{
    public static IServiceCollection AddUtilities(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<IPasswordHasher, IdentityPasswordHasher>();
        services.AddSingleton<SetupLock>();
        return services;
    }
}
