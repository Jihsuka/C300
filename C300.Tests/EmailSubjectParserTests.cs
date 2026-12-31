using C300.Submissions;

namespace C300.Tests;

public class EmailSubjectParserTests
{
    [Fact]
    public void ExtractTicketId_ReadsReplySubject()
    {
        Assert.Equal(10, EmailSubjectParser.ExtractTicketId("Re: #10 Printer offline"));
        Assert.Equal(11, EmailSubjectParser.ExtractTicketId("RE: ticket #11: upgrade"));
    }

    [Fact]
    public void ExtractTicketId_IgnoresNonReplySubjects()
    {
        Assert.Null(EmailSubjectParser.ExtractTicketId("Issue #10 printer offline"));
        Assert.Null(EmailSubjectParser.ExtractTicketId("Hello"));
    }
}
