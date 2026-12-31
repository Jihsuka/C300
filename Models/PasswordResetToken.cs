using System.ComponentModel.DataAnnotations;

namespace C300.Models;

/// <summary>
/// Time-limited token for password reset flow.
/// </summary>
public class PasswordResetToken
{
    public int Pid { get; set; }
    [Required] public string Email { get; set; } = string.Empty;
    [Required] public string TokenHash { get; set; } = string.Empty; // SHA-256 of random token
    public DateTime ExpiresAt { get; set; }
    public bool IsUsed { get; set; } = false;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string? UsedByIp { get; set; }
}
