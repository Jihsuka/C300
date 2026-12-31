using System.ComponentModel.DataAnnotations;

namespace C300.Models;

/// <summary>
/// Form used by admin to register a new helpdesk staff member.
/// </summary>
public class RegisterStaffForm
{
    [Required(ErrorMessage = "Please enter staff User ID.")]
    [RegularExpression(@"^2\d{7}$", ErrorMessage = "User ID must start with 2 and be 8 digits.")]
    [StringLength(8, MinimumLength = 8)]
    [Display(Name = "User ID")]
    public string UserId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Temporary password is required.")]
    [StringLength(128, MinimumLength = 8, ErrorMessage = "Password must be 8-128 characters.")]
    [DataType(DataType.Password)]
    [Display(Name = "Temporary Password")]
    public string TemporaryPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please confirm the password.")]
    [Compare(nameof(TemporaryPassword), ErrorMessage = "Passwords do not match.")]
    [DataType(DataType.Password)]
    [Display(Name = "Confirm Password")]
    public string TemporaryPasswordConfirm { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Invalid email address.")]
    [RegularExpression(@"\d{8}@myrp\.edu\.sg$", ErrorMessage = "Email must be 8 digits followed by @myrp.edu.sg.")]
    [Display(Name = "Work Email")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Mobile number is required.")]
    [RegularExpression(@"^[89]\d{7}$", ErrorMessage = "Mobile must be 8 digits starting with 8 or 9.")]
    [StringLength(8, MinimumLength = 8)]
    [Display(Name = "Mobile Number")]
    public string MobileNo { get; set; } = string.Empty;
}
