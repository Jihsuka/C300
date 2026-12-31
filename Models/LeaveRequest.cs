using System.ComponentModel.DataAnnotations;
using C300.Submissions;

namespace C300.Models;

public class LeaveRequest
{
    public int Pid { get; set; }
    [Required] public string SubmittedById { get; set; } = string.Empty;
    [Required] public DateTime From { get; set; }
    [Required] public DateTime To { get; set; }
    [Required] public string Reason { get; set; } = string.Empty;
    [Required] public LeaveStatus Status { get; set; } = LeaveStatus.Pending;
    public string? ReviewedById { get; set; }
    public string? ReviewNotes { get; set; }
    public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ReviewedAt { get; set; }
}
