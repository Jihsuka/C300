using C300.Models;

namespace C300.Models;

public class MyLeaveRequestViewModel
{
    public LeaveRequestForm Form { get; set; } = new();
    public List<LeaveRequest> Leaves { get; set; } = new();
}