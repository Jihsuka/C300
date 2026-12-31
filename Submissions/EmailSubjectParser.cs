using System.Text.RegularExpressions;

namespace C300.Submissions;

public static class EmailSubjectParser
{
    private static readonly Regex ReplyPattern = new(@"^Re:\s*(?:ticket\s*)?#\s*(\d+)", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static int? ExtractTicketId(string? subject)
    {
        if (string.IsNullOrWhiteSpace(subject)) return null;
        var match = ReplyPattern.Match(subject.Trim());
        return match.Success && int.TryParse(match.Groups[1].Value, out var id) ? id : null;
    }
}
