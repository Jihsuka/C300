using System.ComponentModel.DataAnnotations;
using C300.Submissions;

namespace C300.Models;

/// <summary>
/// Represents the authenticated user record in ITuser.
/// Used by Dapper as a lightweight projection for auth lookups.
/// </summary>
public class ApplicationUser
{
    public int Pid { get; set; }

    [Required] public string UserId { get; set; } = string.Empty;
    [Required] public string UserPw { get; set; } = string.Empty; // BCrypt hash
    [Required] public string Email { get; set; } = string.Empty;
    [Required] public string MobileNo { get; set; } = string.Empty;
    [Required] public string NationalId { get; set; } = string.Empty;   // legacy alias for backwards compat
    [Required] public AppRole UserRole { get; set; }
    [Required] public string School { get; set; } = string.Empty;
    public DateTime? LastLogin { get; set; }
    public bool IsAvailable { get; set; }
    public bool MustChangePassword { get; set; } = false;
    public bool IsAccountLocked { get; set; } = false;
}
