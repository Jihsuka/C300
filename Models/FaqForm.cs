using System.ComponentModel.DataAnnotations;

namespace C300.Models;

public class FaqForm
{
    public int FaqId { get; set; }
    [Required] public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    [Required] public string Answer { get; set; } = string.Empty;
}
