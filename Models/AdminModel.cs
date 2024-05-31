using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace C300.Models;

public class AdminModel
{

    [RegularExpression(@"^2[0-9]*$", ErrorMessage = "User ID must start with the number 2 and consist of only numbers.")]
    [Required(ErrorMessage = "Please enter User ID")]
    [Remote(action: "VerifyUserID", controller: "Account")]
    [StringLength(8, MinimumLength = 8, ErrorMessage = "User ID has to be 8 characters.")]
    public string UserId { get; set; } = null!;

    [Required(ErrorMessage = "Please enter Password")]
    [DataType(DataType.Password)]
    [StringLength(20, MinimumLength = 5, ErrorMessage = "Password must at least 5 characters.")]
    public string UserPw { get; set; } = null!;

    [Compare("UserPw", ErrorMessage = "Passwords do not match.")]
    [DataType(DataType.Password)]
    public string UserPw2 { get; set; } = null!;

    [Required(ErrorMessage = "Please enter mobile number")]
    [StringLength(8, MinimumLength = 8, ErrorMessage = "Mobile number must be 8 characters long")]
    [RegularExpression(@"\b[89]\d{7}\b", ErrorMessage = "Mobile number can only start with 8 or 9 and only digits")]
    public string MobileNo { get; set; } = null!;

    [RegularExpression(@"\b\d{8}@myrp\.edu\.sg\b", ErrorMessage = "Please enter a valid email ending with 8 digits followed by @myrp.edu.sg")]
    [Required(ErrorMessage = "Please enter Email")]
    [EmailAddress(ErrorMessage = "Invalid Email")]
    public string Email { get; set; } = null!;

    public bool? UserRole { get; set; }
}
