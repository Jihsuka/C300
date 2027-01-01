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

    [Display(Name = "Impact")]
    public ImpactLevel Impact { get; set; } = ImpactLevel.Medium;

    [Display(Name = "Urgency")]
    public UrgencyLevel Urgency { get; set; } = UrgencyLevel.Medium;

    [Display(Name = "Location")]
    [StringLength(200)]
    public string? Location { get; set; }

    [Display(Name = "Asset tag")]
    [StringLength(80)]
    public string? AssetTag { get; set; }

    [Display(Name = "CI ID")]
    [StringLength(80)]
    public string? CiId { get; set; }

    [Display(Name = "Custom fields (Key: Value per line)")]
    [StringLength(4000)]
    public string? CustomFieldsText { get; set; }

    [Display(Name = "Attachment (optional)")]
    [DataType(DataType.Upload)]
    public IFormFile? Attachment { get; set; }

    [Display(Name = "Additional notes")]
    [StringLength(1000)]
    public string? Notes { get; set; }

    public List<KnowledgeArticle> Suggestions { get; set; } = new();
}
