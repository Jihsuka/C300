using BCrypt.Net;

namespace C300.Utils;

/// <summary>
/// BCrypt-Next wrapper — provides consistent hashing/verification
/// across the app and hides the library choice from controllers.
/// </summary>
public static class PasswordHasher
{
    private const int WorkFactor = 12;

    public static string Hash(string plainText)
    {
        if (string.IsNullOrWhiteSpace(plainText))
            throw new ArgumentException("Password cannot be empty.", nameof(plainText));

        return BCrypt.Net.BCrypt.HashPassword(plainText, workFactor: WorkFactor);
    }

    public static bool Verify(string plainText, string? hashed)
    {
        if (string.IsNullOrEmpty(hashed)) return false;
        return BCrypt.Net.BCrypt.Verify(plainText, hashed);
    }
}
