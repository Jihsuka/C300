using System.ComponentModel.DataAnnotations;

namespace C300.Models;

public class ForgotPasswordForm
{
    [Required(ErrorMessage = "Please enter your email.")]
    [EmailAddress(ErrorMessage = "Invalid email address.")]
    [Display(Name = "Email Address")]
    public string Email { get; set; } = string.Empty;
}
