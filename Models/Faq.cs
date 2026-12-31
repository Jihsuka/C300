using C300.Submissions;

namespace C300.Models;

public class Faq
{
    public int FaqId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Answer { get; set; } = string.Empty;
}
