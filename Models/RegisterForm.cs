using System.ComponentModel.DataAnnotations;

namespace C300.Models;

/// <summary>
/// Self-registration form displayed to guests.
/// </summary>
public class RegisterForm
{
    [Required(ErrorMessage = "Please enter your first name.")]
    [Display(Name = "First Name")]
    [StringLength(30)]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter your last name.")]
    [Display(Name = "Last Name")]
    [StringLength(30)]
    public string LastName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter your student/staff ID.")]
    [Display(Name = "User ID")]
    [RegularExpression(@"^2\d{7}$", ErrorMessage = "User ID must start with 2 and be 8 digits (e.g. 22012345).")]
    [StringLength(8, MinimumLength = 8)]
    public string UserId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required.")]
    [StringLength(128, MinimumLength = 8, ErrorMessage = "Password must be 8-128 characters.")]
    [DataType(DataType.Password)]
    [Display(Name = "Password")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please confirm your password.")]
    [Compare(nameof(Password), ErrorMessage = "Passwords do not match.")]
    [DataType(DataType.Password)]
    [Display(Name = "Confirm Password")]
    public string PasswordConfirm { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Invalid email address.")]
    [RegularExpression(@"\d{8}@myrp\.edu\.sg$", ErrorMessage = "Email must be 8 digits followed by @myrp.edu.sg.")]
    [Display(Name = "RP Email")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Mobile number is required.")]
    [RegularExpression(@"^[89]\d{7}$", ErrorMessage = "Mobile must be 8 digits starting with 8 or 9.")]
    [StringLength(8, MinimumLength = 8)]
    [Display(Name = "Mobile Number")]
    public string MobileNo { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please select your school.")]
    [Display(Name = "School")]
    public string School { get; set; } = string.Empty;
}
