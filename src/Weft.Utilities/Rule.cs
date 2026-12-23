using System.Diagnostics.CodeAnalysis;
using Weft.Contracts;

namespace Weft.Utilities;

/// <summary>
/// One-line guard clauses that throw Weft's exceptions with a plain sentence. Each check reads as what must hold,
/// and the compiler still knows it holds afterwards. The core throws those exceptions only through here; the API
/// host (Weft.Api), which can't reference this project, throws its own.
/// </summary>
public static class Rule
{
    /// <summary>Throws a <see cref="RuleViolationException"/> unless <paramref name="condition"/> holds.</summary>
    public static void Require([DoesNotReturnIf(false)] bool condition, string message)
    {
        if (!condition)
        {
            throw new RuleViolationException(message);
        }
    }

    /// <summary>Throws a <see cref="NotAllowedException"/> unless <paramref name="condition"/> holds.</summary>
    public static void Allowed([DoesNotReturnIf(false)] bool condition, string message)
    {
        if (!condition)
        {
            throw new NotAllowedException(message);
        }
    }

    /// <summary>A <see cref="NotSignedInException"/> to throw, for a sign-in that is refused.</summary>
    public static NotSignedInException SignInRefused(string message) => new(message);

    /// <summary>Throws a <see cref="ConflictException"/> if <paramref name="conflict"/> holds.</summary>
    public static void NoConflict([DoesNotReturnIf(true)] bool conflict, string message)
    {
        if (conflict)
        {
            throw new ConflictException(message);
        }
    }

    /// <summary>Throws a <see cref="NotFoundException"/> unless <paramref name="found"/> holds.</summary>
    public static void Found([DoesNotReturnIf(false)] bool found, string message)
    {
        if (!found)
        {
            throw new NotFoundException(message);
        }
    }

    /// <summary>
    /// The <see cref="RuleViolationException"/> to throw from a <c>catch</c> block, where a file or setting that
    /// couldn't be read becomes a plain sentence: <c>throw Rule.Violation("…");</c>.
    /// </summary>
    public static RuleViolationException Violation(string message) => new(message);

    /// <summary>The value, or a <see cref="NotFoundException"/> if there is none.</summary>
    public static T OrNotFound<T>([NotNull] this T? value, string message)
        where T : class =>
        value ?? throw new NotFoundException(message);

    /// <summary>The value, or a <see cref="NotFoundException"/> if there is none.</summary>
    public static T OrNotFound<T>([NotNull] this T? value, string message)
        where T : struct =>
        value ?? throw new NotFoundException(message);

    /// <summary>The value, or a <see cref="RuleViolationException"/> if there is none.</summary>
    public static T OrRuleViolation<T>([NotNull] this T? value, string message)
        where T : class =>
        value ?? throw new RuleViolationException(message);

    /// <summary>The value, or a <see cref="RuleViolationException"/> if there is none.</summary>
    public static T OrRuleViolation<T>([NotNull] this T? value, string message)
        where T : struct =>
        value ?? throw new RuleViolationException(message);
}
