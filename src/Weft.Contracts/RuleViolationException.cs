namespace Weft.Contracts;

/// <summary>The request or configuration breaks a rule, such as a card without a title.</summary>
public sealed class RuleViolationException(string message) : WeftException(message);
