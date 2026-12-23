using Microsoft.Extensions.DependencyInjection;
using Weft.Accounts.Engines;
using Weft.Accounts.Managers;
using Weft.ResourceAccess.Contracts.Services;
using Weft.Utilities;

namespace Weft.Core.Tests.Support;

/// <summary>
/// Managers built on the fakes, with the real engines. They are made by dependency injection, so a manager that takes
/// a new accessor or engine needs only that registered here, not a change to every test.
/// </summary>
internal sealed class TestCore
{
    private readonly Lazy<ServiceProvider> services;

    public TestCore()
    {
        services = new(Register);
    }

    public FixedClock Clock { get; } = new();

    public FakeAccounts Accounts { get; } = new();

    public FakeWorkspaces Workspaces { get; } = new();

    public FakeMessages Messages { get; } = new();

    public SetupLock SetupLock { get; } = new();

    public AccountManager AccountManager() => Make<AccountManager>();

    private T Make<T>()
        where T : notnull => services.Value.GetRequiredService<T>();

    private ServiceProvider Register()
    {
        var registry = new ServiceCollection();

        // Resources: the fakes.
        registry.AddSingleton<TimeProvider>(Clock);
        registry.AddSingleton<IAccountAccess>(Accounts);
        registry.AddSingleton<IWorkspaceAccess>(Workspaces);
        registry.AddSingleton<IMessageAccess>(Messages);
        registry.AddSingleton<IPasswordHasher, IdentityPasswordHasher>();
        registry.AddSingleton(SetupLock);

        // Engines: the real ones.
        registry.AddSingleton<SecurityEngine>();
        registry.AddTransient<AccountValidationEngine>();

        // Managers.
        registry.AddTransient<AccountManager>();
        return registry.BuildServiceProvider();
    }
}
