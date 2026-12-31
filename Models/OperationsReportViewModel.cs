namespace C300.Models;

public class OperationsReportViewModel
{
    public int Open { get; set; }
    public int Resolved { get; set; }
    public int Closed { get; set; }
    public int UnassignedOpen { get; set; }
    public int TopCategory { get; set; }
    public string TopCategoryName { get; set; } = string.Empty;
    public int CsatSurveys { get; set; }
    public int CsatSubmitted { get; set; }
    public double? CsatAverage { get; set; }
    public List<CategoryCount> TopCategories { get; set; } = new();
}

public class CategoryCount
{
    public string Category { get; set; } = string.Empty;
    public int Count { get; set; }
}
