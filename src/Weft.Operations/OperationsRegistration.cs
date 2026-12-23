using Microsoft.Extensions.DependencyInjection;

namespace Weft.Operations;

/// <summary>Wires up the maintenance and notification managers and the engines behind them. Empty for now.</summary>
public static class OperationsRegistration
{
    public static IServiceCollection AddOperations(this IServiceCollection services) => services;
}
