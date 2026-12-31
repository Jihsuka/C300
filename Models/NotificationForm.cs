using System.ComponentModel.DataAnnotations;

namespace C300.Models;

public class NotificationForm
{
    [Required] [StringLength(120)] public string Title { get; set; } = string.Empty;
    [Required] [StringLength(2000)] public string Body { get; set; } = string.Empty;
    [Required] public DateTime StartsAt { get; set; } = DateTime.UtcNow;
    public DateTime? ExpiresAt { get; set; }

    [Range(0, 100)] public int PinPriority { get; set; } = 0;
}
