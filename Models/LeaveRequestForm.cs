using System.ComponentModel.DataAnnotations;

namespace C300.Models;

public class LeaveRequestForm
{
    [Required] public string SubmittedBy { get; set; } = string.Empty;
    [Required] public DateTime From { get; set; } = DateTime.Today;
    [Required] public DateTime To { get; set; } = DateTime.Today;
    [Required] [StringLength(200)] public string Reason { get; set; } = string.Empty;
}
