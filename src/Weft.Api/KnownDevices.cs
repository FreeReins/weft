using System.Globalization;
using Microsoft.AspNetCore.DataProtection;
using Weft.Contracts.Messages;

namespace Weft.Api;

/// <summary>
/// Remembers, in an encrypted cookie, which account a browser has signed in to. Account lockout doesn't apply to such
/// a device, so someone guessing passwords from elsewhere can't keep the owner out. The cookie only lets its device
/// try a password; it signs nobody in. It holds the account's session version too, so a password change or signing
/// out everywhere stops older devices counting as known.
/// </summary>
public static class KnownDevices
{
    /// <summary>The cookie's name.</summary>
    public const string CookieName = "weft.device";

    /// <summary>How long a device is remembered after it last signed in.</summary>
    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(365);

    private const string Purpose = "Weft.KnownDevice.v2";

    /// <summary>The account this browser signed in to before, or null when it has no valid cookie.</summary>
    public static KnownDevice? Read(HttpContext http)
    {
        if (!http.Request.Cookies.TryGetValue(CookieName, out var value) || string.IsNullOrEmpty(value))
        {
            return null;
        }

        try
        {
            var parts = Protector(http).Unprotect(value).Split(':');
            if (parts.Length == 2
                && Guid.TryParse(parts[0], out var userId)
                && int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var version))
            {
                return new KnownDevice(userId, version);
            }

            return null;
        }
        catch (System.Security.Cryptography.CryptographicException)
        {
            return null;
        }
    }

    /// <summary>Remembers that this browser signed in to the account in <paramref name="session"/>, for <see cref="Lifetime"/>.</summary>
    public static void Remember(HttpContext http, SessionInfo session) =>
        http.Response.Cookies.Append(CookieName, Protector(http).Protect(Value(session)), new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Strict,
            Secure = http.Request.IsHttps,
            Path = "/api/account",
            MaxAge = Lifetime,
            IsEssential = true,
        });

    private static string Value(SessionInfo session) =>
        string.Create(CultureInfo.InvariantCulture, $"{session.UserId}:{session.SessionVersion}");

    private static IDataProtector Protector(HttpContext http) =>
        http.RequestServices.GetRequiredService<IDataProtectionProvider>().CreateProtector(Purpose);
}
