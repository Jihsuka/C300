using System.ComponentModel.DataAnnotations;

namespace C300.Models;

/// <summary>
/// Ticket file attachment. Stored in Azure Blob / local folder depending on environment.
/// </summary>
public class TicketAttachment
{
    public int Pid { get; set; }
    public int TicketId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string StoredFileName { get; set; } = string.Empty;   // GUID to prevent path traversal
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public string UploadedById { get; set; } = string.Empty;
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
}
