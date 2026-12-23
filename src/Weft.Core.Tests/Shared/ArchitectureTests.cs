using System.CodeDom.Compiler;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Weft.ResourceAccess;
using Weft.ResourceAccess.Contracts.Services;

namespace Weft.Core.Tests.Shared;

/// <summary>
/// Keeps the layers honest. Calls only go down: clients call managers, managers call engines and resource
/// accessors, engines call accessors (only the *ValidationEngine ones do), and nothing calls sideways within a layer.
/// Dependencies are read from constructors and from method bodies, so a static call counts as much as an injected one.
/// </summary>
public class ArchitectureTests
{
    private static readonly Assembly Contracts = typeof(Weft.Contracts.MessageQueues).Assembly;

    private static readonly Assembly Utilities = typeof(Weft.Utilities.UtilitiesRegistration).Assembly;

    private static readonly Assembly ResourceAccess = typeof(ResourceAccessRegistration).Assembly;

    private static readonly Assembly Core = typeof(CoreRegistration).Assembly;

    private static readonly Assembly Api = System.Reflection.Assembly.Load("Weft.Api");

    /// <summary>The subsystem projects: each holds managers and the engines only it uses, and never references another.</summary>
    private static readonly Assembly[] Subsystems =
    [
        typeof(Weft.Accounts.AccountsRegistration).Assembly,
        typeof(Weft.Boards.BoardsRegistration).Assembly,
        typeof(Weft.Operations.OperationsRegistration).Assembly,
    ];

    /// <summary>What every subsystem project may reference.</summary>
    private static readonly string[] BelowSubsystems = ["Weft.Contracts", "Weft.Utilities", "Weft.ResourceAccess"];

    /// <summary>The Weft projects each project may reference (MAP §1): references only point down.</summary>
    private static readonly Dictionary<Assembly, string[]> AllowedReferences = new Dictionary<Assembly, string[]>
    {
        [Contracts] = [],
        [Utilities] = ["Weft.Contracts"],
        [ResourceAccess] = ["Weft.Contracts", "Weft.Utilities"],
        [Core] = [.. BelowSubsystems, .. Subsystems.Select(subsystem => subsystem.GetName().Name!)],
        [Api] = ["Weft.Contracts", "Weft.Core"],
    }.Concat(Subsystems.Select(subsystem => KeyValuePair.Create(subsystem, BelowSubsystems))).ToDictionary();

    /// <summary>The projects that hold managers and engines: Weft.Core and the subsystems.</summary>
    private static IEnumerable<Type> Layered() => Subsystems.Append(Core).SelectMany(assembly => assembly.GetTypes());

    private static IEnumerable<Type> Everything() =>
        new[] { Contracts, Utilities, ResourceAccess }.SelectMany(assembly => assembly.GetTypes()).Concat(Layered());

    /// <summary>
    /// The types of one layer: Managers is every <c>.Managers</c> folder of Weft.Core and the subsystems; Engines
    /// is every <c>.Engines</c> folder of those; the others are projects.
    /// </summary>
    private static IEnumerable<Type> In(string area) => area switch
    {
        "ResourceAccess" => ResourceAccess.GetTypes(),
        "Utilities" => Utilities.GetTypes(),
        "Engines" => Layered().Where(InEnginesFolder),
        "Managers" => Layered().Where(InManagersFolder),
        _ => throw new ArgumentOutOfRangeException(nameof(area), area, "No such layer."),
    };

    private static bool InManagersFolder(Type type) => type.Namespace?.EndsWith(".Managers", StringComparison.Ordinal) == true;

    private static bool IsManager(Type type) =>
        InManagersFolder(type) && type.Name.EndsWith("Manager", StringComparison.Ordinal)
        || type.Namespace == "Weft.Contracts.Services";

    private static bool InEnginesFolder(Type type) => type.Namespace?.Split('.').Contains("Engines") == true;

    private static bool IsEngine(Type type) => InEnginesFolder(type) && type.Name.EndsWith("Engine", StringComparison.Ordinal);

    /// <summary>
    /// A class an engine is built from, such as a ranking helper: in an Engines folder, but not an
    /// engine, data, extensions or a plug-in.
    /// </summary>
    private static bool IsEnginePart(Type type) =>
        InEnginesFolder(type) && IsWrittenClass(type) && !IsEngine(type) && !IsData(type) && !IsExtensions(type) && !IsPlugIn(type);

    /// <summary>A record, or anything in a <c>Contracts</c> folder: data with no logic.</summary>
    private static bool IsData(Type type) =>
        type.GetMethod("<Clone>$") is not null || type.Namespace?.Split('.').Contains("Contracts") == true;

    private static bool IsExtensions(Type type) =>
        type.IsAbstract && type.IsSealed && type.Name.EndsWith("Extensions", StringComparison.Ordinal);

    /// <summary>One of the interchangeable parts an engine is given, such as an import file format: it implements an engine contract.</summary>
    private static bool IsPlugIn(Type type) =>
        type.GetInterfaces().Any(contract => InEnginesFolder(contract) && contract.Namespace!.Split('.').Contains("Contracts"));

    private static bool IsAccessor(Type type) => type.Namespace == "Weft.ResourceAccess.Contracts.Services" && type.IsInterface;

    /// <summary>Classes as written: not nested, so the compiler's lambda and state machine classes count as their owner's.</summary>
    private static bool IsWrittenClass(Type type) =>
        type.IsClass && !type.IsNested && !type.Name.Contains('<')
        && !type.IsDefined(typeof(CompilerGeneratedAttribute)) && !type.IsDefined(typeof(GeneratedCodeAttribute));

    /// <summary>An extension class of a type, such as <c>MessageAccessExtensions</c> of <c>IMessageAccess</c>, is part of that type.</summary>
    private static bool Extends(Type owner, Type type) =>
        owner.Name == $"{(type.IsInterface ? type.Name[1..] : type.Name)}Extensions";

    private static IEnumerable<(Type Owner, Type Dependency)> Dependencies(IEnumerable<Type> owners) =>
        owners
            .Where(IsWrittenClass)
            .SelectMany(type => type.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                .SelectMany(constructor => constructor.GetParameters())
                .Select(parameter => parameter.ParameterType)
                .Concat(IlReferences.Of(type))
                .Where(dependency => dependency != type && !Extends(type, dependency))
                .Distinct()
                .Select(dependency => (type, dependency)));

    private static string Describe(IEnumerable<(Type Owner, Type Dependency)> found) =>
        string.Join("; ", found.Select(pair => $"{pair.Owner.Name} -> {pair.Dependency.Name}"));

    [Test]
    public async Task Managers_never_call_other_managers()
    {
        var sideways = Dependencies(In("Managers")).Where(pair => IsManager(pair.Dependency)).ToList();

        await Assert.That(Describe(sideways)).IsEqualTo(string.Empty);
    }

    [Test]
    public async Task Engines_never_call_managers_or_other_engines()
    {
        var wrong = Dependencies(In("Engines")).Where(pair => IsManager(pair.Dependency) || IsEngine(pair.Dependency)).ToList();

        await Assert.That(Describe(wrong)).IsEqualTo(string.Empty);
    }

    [Test]
    public async Task Engines_have_no_static_members_to_call()
    {
        const BindingFlags statics = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.DeclaredOnly;
        var members = In("Engines")
            .Where(type => IsEngine(type) && IsWrittenClass(type))
            .SelectMany(type => type.GetMethods(statics).Where(method => !method.IsPrivate && !method.IsSpecialName).Cast<MemberInfo>()
                .Concat(type.GetProperties(statics).Where(property => property.GetMethod is { IsPrivate: false }))
                .Concat(type.GetFields(statics).Where(field => !field.IsPrivate && !field.IsLiteral))
                .Where(member => !member.Name.Contains('<'))
                .Select(member => $"{type.Name}.{member.Name}"))
            .Distinct()
            .ToList();

        await Assert.That(string.Join(", ", members)).IsEqualTo(string.Empty)
            .Because("inject the engine, or move logic with no business rule to a <Type>Extensions class; constants are fine");
    }

    [Test]
    public async Task Managers_call_engines_not_their_parts()
    {
        var wrong = Dependencies(In("Managers")).Where(pair => IsEnginePart(pair.Dependency)).ToList();

        await Assert.That(Describe(wrong)).IsEqualTo(string.Empty)
            .Because("a manager asks an engine; the classes an engine is built from, are its own");
    }

    [Test]
    public async Task Only_validation_engines_read_through_accessors()
    {
        var readers = Dependencies(In("Engines")).Where(pair => IsAccessor(pair.Dependency)).Select(pair => pair.Owner).Distinct().ToList();

        await Assert.That(string.Join(",", readers.Where(type => !type.Name.EndsWith("ValidationEngine", StringComparison.Ordinal)).Select(type => type.Name)))
            .IsEqualTo(string.Empty);
    }

    [Test]
    public async Task Accessors_call_only_their_resources()
    {
        var upward = Dependencies(In("ResourceAccess"))
            .Where(pair => IsManager(pair.Dependency) || IsEngine(pair.Dependency) || IsAccessor(pair.Dependency))
            .ToList();

        await Assert.That(Describe(upward)).IsEqualTo(string.Empty);
    }

    [Test]
    public async Task Only_managers_commit_and_publish_messages()
    {
        var others = Dependencies(Everything().Where(type => !InManagersFolder(type)))
            .Where(pair => pair.Dependency == typeof(IMessageAccess))
            .ToList();

        await Assert.That(Describe(others)).IsEqualTo(string.Empty);
    }

    [Test]
    public async Task Utilities_depend_on_no_layer()
    {
        var wrong = Dependencies(In("Utilities"))
            .Where(pair => IsManager(pair.Dependency) || IsEngine(pair.Dependency) || IsAccessor(pair.Dependency))
            .ToList();

        await Assert.That(Describe(wrong)).IsEqualTo(string.Empty);
    }

    [Test]
    public async Task Only_the_registration_is_public_in_the_core()
    {
        var exposed = Core.GetExportedTypes().Where(type => type != typeof(CoreRegistration)).Select(type => type.FullName).ToList();

        await Assert.That(string.Join(", ", exposed)).IsEqualTo(string.Empty);
    }

    [Test]
    public async Task Only_the_registration_is_public_in_the_subsystems()
    {
        var exposed = Subsystems
            .SelectMany(subsystem => subsystem.GetExportedTypes())
            .Where(type => !type.Name.EndsWith("Registration", StringComparison.Ordinal))
            .Select(type => type.FullName)
            .ToList();

        await Assert.That(string.Join(", ", exposed)).IsEqualTo(string.Empty);
    }

    [Test]
    public async Task Only_the_accessor_contracts_and_the_registration_are_public_in_resource_access()
    {
        var exposed = ResourceAccess.GetExportedTypes()
            .Where(type => type != typeof(ResourceAccessRegistration) && type != typeof(ResourceAccessOptions)
                && type.Namespace?.StartsWith("Weft.ResourceAccess.Contracts", StringComparison.Ordinal) != true)
            .Select(type => type.FullName)
            .ToList();

        await Assert.That(string.Join(", ", exposed)).IsEqualTo(string.Empty);
    }

    [Test]
    public async Task Project_references_only_point_down()
    {
        var wrong = AllowedReferences
            .SelectMany(pair => pair.Key.GetReferencedAssemblies()
                .Select(reference => reference.Name!)
                .Where(name => name.StartsWith("Weft.", StringComparison.Ordinal) && !pair.Value.Contains(name))
                .Select(name => $"{pair.Key.GetName().Name} -> {name}"))
            .ToList();

        await Assert.That(string.Join("; ", wrong)).IsEqualTo(string.Empty);
    }

    [Test]
    public async Task Every_manager_interface_has_one_implementation()
    {
        var unimplemented = typeof(Weft.Contracts.MessageQueues).Assembly.GetTypes()
            .Where(type => type.IsInterface && type.Namespace == "Weft.Contracts.Services")
            .Where(service => In("Managers").Count(type => type.IsClass && service.IsAssignableFrom(type)) != 1)
            .Select(service => service.Name)
            .ToList();

        await Assert.That(string.Join(",", unimplemented)).IsEqualTo(string.Empty);
    }

    /// <summary>
    /// The managers are internal, so Wolverine's code generation (run by the image build, not by the tests) refuses
    /// any endpoint or handler whose manager it wasn't told to ask the container for.
    /// </summary>
    [Test]
    public async Task Wolverine_asks_the_container_for_every_manager()
    {
        var registration = File.ReadAllText(Path.Combine(FindRoot(), "src", "Weft.Api", "ServiceRegistration.cs"));
        var missing = typeof(Weft.Contracts.MessageQueues).Assembly.GetTypes()
            .Where(type => type.IsInterface && type.Namespace == "Weft.Contracts.Services" && type.Name.EndsWith("Manager", StringComparison.Ordinal))
            .Where(service => !registration.Contains($"AlwaysUseServiceLocationFor<{service.Name}>()", StringComparison.Ordinal))
            .Select(service => service.Name)
            .ToList();

        await Assert.That(missing).IsEmpty().Because("add each to ResolveWeftServicesFromContainer in ServiceRegistration.cs");
    }

    [Test]
    public async Task Exceptions_are_thrown_through_Rule()
    {
        var root = FindRoot();
        var thrown = new Regex(@"throw new (RuleViolation|NotFound|Conflict|NotAllowed)Exception\b");
        var outside = new[] { "Weft.Utilities", "Weft.ResourceAccess", "Weft.Core" }
            .Concat(Subsystems.Select(subsystem => subsystem.GetName().Name!))
            .SelectMany(project => Directory.EnumerateFiles(Path.Combine(root, "src", project), "*.cs", SearchOption.AllDirectories))
            .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Where(path => Path.GetFileName(path) != "Rule.cs")
            .Where(path => thrown.IsMatch(File.ReadAllText(path)))
            .Select(path => Path.GetRelativePath(root, path).Replace('\\', '/'))
            .ToList();

        await Assert.That(outside).IsEmpty().Because("guard with Rule.Require, Rule.Found, .OrNotFound() and the rest, or throw Rule.Violation(...) from a catch");
    }

    private static string FindRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "src", "Weft.slnx")))
            {
                return dir.FullName;
            }
        }

        throw new InvalidOperationException("src/Weft.slnx wasn't found above the test folder.");
    }
}
