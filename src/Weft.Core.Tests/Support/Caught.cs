namespace Weft.Core.Tests.Support;

internal static class Caught
{
    /// <summary>The exception <paramref name="action"/> throws, or null when it doesn't throw one of that type.</summary>
    public static async Task<TException?> From<TException>(Func<Task> action)
        where TException : Exception
    {
        try
        {
            await action();
            return null;
        }
        catch (TException exception)
        {
            return exception;
        }
    }
}
