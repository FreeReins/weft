namespace Weft.Contracts;

/// <summary>Base type for failures that are reported to the caller with a plain message.</summary>
public abstract class WeftException(string message, Exception? innerException = null)
    : Exception(message, innerException);
