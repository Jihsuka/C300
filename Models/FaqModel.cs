using System.ComponentModel.DataAnnotations;

namespace C300.Models;

public class Faqmodel

{
    public int FaqID { get; set; }
    [Required(ErrorMessage = "Please enter Title")]
    public string FaqTitle { get; set; } = null!;
    [Required(ErrorMessage = "Please enter Description")]
    public string? FaqDescription { get; set; } = null;
    [Required(ErrorMessage = "Please enter the Answer")]
    public string FaqAnswer { get; set; } = null!;
}
