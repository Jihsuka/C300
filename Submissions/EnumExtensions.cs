namespace C300.Submissions;

public static class EnumExtensions
{
    public static string ToDisplayString(this ThreatLevel level) => level switch
    {
        ThreatLevel.Low => "Low",
        ThreatLevel.Medium => "Medium",
        ThreatLevel.High => "High",
        ThreatLevel.Critical => "Critical",
        _ => level.ToString()
    };

    public static string ToDisplayString(this CategoryType cat) => cat switch
    {
        CategoryType.Hardware => "Hardware",
        CategoryType.Software => "Software",
        CategoryType.Network => "Network",
        CategoryType.ServiceRequest => "Service Request",
        CategoryType.AccountAccess => "Account / Access",
        CategoryType.Other => "Other",
        _ => cat.ToString()
    };

    public static string ToDisplayString(this TicketStatus status) => status switch
    {
        TicketStatus.Submitted => "Submitted",
        TicketStatus.Open => "Open",
        TicketStatus.Pending => "Pending",
        TicketStatus.Resolved => "Resolved",
        TicketStatus.Closed => "Closed",
        _ => status.ToString()
    };

    public static string ToDisplayString(this AppRole role) => role switch
    {
        AppRole.User => "User",
        AppRole.Helpdesk => "Helpdesk",
        AppRole.Admin => "Admin",
        _ => role.ToString()
    };

    public static string BadgeClass(this TicketStatus status) => status switch
    {
        TicketStatus.Submitted => "bg-secondary",
        TicketStatus.Open => "bg-primary",
        TicketStatus.Pending => "bg-info text-dark",
        TicketStatus.Resolved => "bg-success",
        TicketStatus.Closed => "bg-dark",
        _ => "bg-secondary"
    };

    public static string BadgeClass(this ThreatLevel level) => level switch
    {
        ThreatLevel.Low => "bg-success",
        ThreatLevel.Medium => "bg-warning text-dark",
        ThreatLevel.High => "bg-danger",
        ThreatLevel.Critical => "bg-danger text-white border border-3 border-dark",
        _ => "bg-secondary"
    };
}
