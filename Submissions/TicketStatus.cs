namespace C300.Submissions;

/// <summary>
/// Ticket lifecycle state machine.
/// </summary>
public enum TicketStatus
{
    Submitted = 0,   // Just created
    Open = 1,        // Assigned, helpdesk looking at it
    Pending = 2,     // Waiting for info / parts / external vendor
    Resolved = 3,    // Solution provided, awaiting user confirmation
    Closed = 4       // Done, ticket is archived
}
