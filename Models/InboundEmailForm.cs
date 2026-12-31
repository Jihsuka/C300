using Microsoft.AspNetCore.Http;

namespace C300.Models;

public class InboundEmailForm
{
    public string From { get; set; } = string.Empty;
    public string To { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string? MessageId { get; set; }
    public string? InReplyTo { get; set; }
    public IFormFile? Attachment { get; set; }
}
