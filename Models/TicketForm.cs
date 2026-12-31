using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using C300.Submissions;

namespace C300.Models;

public class TicketForm
{
    [Required(ErrorMessage = "A short title is required.")]
    [StringLength(80, MinimumLength = 5, ErrorMessage = "Title must be 5-80 characters.")]
    [Display(Name = "Issue Title")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please describe your issue.")]
    [StringLength(4000, MinimumLength = 10, ErrorMessage = "Description must be 10-4000 characters.")]
    [Display(Name = "Description")]
    [DataType(DataType.MultilineText)]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please select a category.")]
    [Display(Name = "Category")]
    public CategoryType Category { get; set; }

    [Required(ErrorMessage = "Please select a priority.")]
    [Display(Name = "Priority")]
    public ThreatLevel Priority { get; set; }

    [Display(Name = "Attachment (optional)")]
    [DataType(DataType.Upload)]
    public IFormFile? Attachment { get; set; }

    [Display(Name = "Additional notes")]
    [StringLength(1000)]
    public string? Notes { get; set; }
}
