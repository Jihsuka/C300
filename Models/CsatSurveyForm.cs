namespace C300.Models;

public class CsatSurveyForm
{
    public string Token { get; set; } = string.Empty;
    public int? Score { get; set; }
    public string? Comment { get; set; }
    public bool? WasResolved { get; set; }
    public bool Skip { get; set; }
}
