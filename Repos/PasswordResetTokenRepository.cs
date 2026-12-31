using C300.Models;
using C300.Utils;
using Dapper;

namespace C300.Repos;

/// <summary>
/// Time-limited password reset tokens.
/// </summary>
public class PasswordResetTokenRepository
{
    private readonly IConfiguration _config;

    public PasswordResetTokenRepository(IConfiguration config) => _config = config;

    public string GenerateToken() => Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));

    public async Task<bool> CreateAsync(string email, string tokenHash, int expiryMinutes, CancellationToken ct = default)
    {
        const string sql = @"INSERT INTO PasswordResetToken (Email, TokenHash, ExpiresAt, CreatedAt)
                             VALUES (@Email, @TokenHash, NOW() + (@Expiry * INTERVAL '1 minute'), NOW())";
        return await Db.ExecuteAsync(sql, new { Email = email, TokenHash = tokenHash, Expiry = expiryMinutes }, ct) == 1;
    }

    public async Task<PasswordResetToken?> GetValidTokenAsync(string email, string plainToken, CancellationToken ct = default)
    {
        const string sql = @"SELECT * FROM PasswordResetToken
                             WHERE Email = @Email AND IsUsed = FALSE AND ExpiresAt > NOW()
                             ORDER BY CreatedAt DESC";
        var rows = await Db.QueryAsync(sql, new { Email = email }, ct);

        foreach (var row in rows)
        {
            if (PasswordHasher.Verify(plainToken, row.tokenhash))
            {
                return new PasswordResetToken
                {
                    Pid = row.pid,
                    Email = row.email,
                    TokenHash = row.tokenhash,
                    ExpiresAt = row.expiresat,
                    IsUsed = row.isused
                };
            }
        }
        return null;
    }

    public async Task<bool> MarkUsedAsync(int pid, CancellationToken ct = default)
    {
        const string sql = "UPDATE PasswordResetToken SET IsUsed = TRUE WHERE Pid = @Id";
        return await Db.ExecuteAsync(sql, new { Id = pid }, ct) == 1;
    }
}
