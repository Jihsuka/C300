namespace C300.Models;

public class HomeViewModel
{
    public List<Notification>? Notifications { get; set; }
    public DashboardStats? DashboardStats { get; set; }
    public HelpdeskDashboard? HelpdeskDashboard { get; set; }
    public UserDashboard? UserDashboard { get; set; }
}
