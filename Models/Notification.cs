using System.ComponentModel.DataAnnotations;
using C300.Submissions;

namespace C300.Models;

/// <summary>
/// In-app notification targeted at a specific user or broadcast.
/// </summary>
public class Notification
{
    public int Pid { get; set; }
    public NotificationType Type { get; set; } = NotificationType.System;
    [Required] public string Title { get; set; } = string.Empty;
    [Required] public string Body { get; set; } = string.Empty;
    public int? RelatedTicketId { get; set; }
    public int PinPriority { get; set; } = 0;    // Higher = sticks to top
    public DateTime StartsAt { get; set; } = DateTime.UtcNow;
    public DateTime? ExpiresAt { get; set; }
    public bool IsActive { get; set; } = true;
    public string? CreatedById { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool IsRead { get; set; }
    public DateTime? ReadAt { get; set; }
}
