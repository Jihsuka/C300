using System.ComponentModel.DataAnnotations;

namespace C300.Models;

public class LoginForm
{
    [Required(ErrorMessage = "Please enter your User ID.")]
    [Display(Name = "User ID")]
    public string UserID { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter your password.")]
    [DataType(DataType.Password)]
    [Display(Name = "Password")]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Remember me")]
    public bool RememberMe { get; set; }
}
