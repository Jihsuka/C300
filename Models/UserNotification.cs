using C300.Submissions;

namespace C300.Models;

/// <summary>
/// Delivery record — tracks which users have seen a notification.
/// </summary>
public class UserNotification
{
    public int Pid { get; set; }
    public int NotificationId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public NotificationDeliveryStatus Status { get; set; } = NotificationDeliveryStatus.Unread;
    public DateTime? ReadAt { get; set; }
    public DateTime DeliveredAt { get; set; } = DateTime.UtcNow;
}
