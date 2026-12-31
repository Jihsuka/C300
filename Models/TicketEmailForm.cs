namespace C300.Models;

public class TicketEmailForm
{
    public int TicketId { get; set; }
    public string TemplateCode { get; set; } = string.Empty;
    public string Recipient { get; set; } = "submitter";
}
