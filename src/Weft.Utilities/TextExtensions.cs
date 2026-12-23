namespace Weft.Utilities;

/// <summary>Normalising text people type.</summary>
public static class TextExtensions
{
    /// <summary>A username as stored and compared: trimmed and lower-case.</summary>
    public static string NormalizeUsername(this string? username) => (username ?? string.Empty).Trim().ToLowerInvariant();
}
