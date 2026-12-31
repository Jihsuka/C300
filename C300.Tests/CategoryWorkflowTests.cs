using C300.Submissions;

namespace C300.Tests;

public class CategoryWorkflowTests
{
    [Fact]
    public void ServiceRequest_CanEnterPendingIntake_AndResolveDirectly()
    {
        Assert.True(TicketWorkflow.IsAllowed(CategoryType.ServiceRequest, TicketStatus.Submitted, TicketStatus.Pending));
        Assert.True(TicketWorkflow.IsAllowed(CategoryType.ServiceRequest, TicketStatus.Pending, TicketStatus.Resolved));
        Assert.True(TicketWorkflow.IsAllowed(CategoryType.ServiceRequest, TicketStatus.Open, TicketStatus.Resolved));
    }

    [Fact]
    public void ServiceRequest_DisallowsReopeningPendingAndClosedReopen()
    {
        Assert.False(TicketWorkflow.IsAllowed(CategoryType.ServiceRequest, TicketStatus.Pending, TicketStatus.Open));
        Assert.False(TicketWorkflow.IsAllowed(CategoryType.ServiceRequest, TicketStatus.Closed, TicketStatus.Open));
    }

    [Fact]
    public void AccountAccess_DisallowsReopeningClosedTicket()
    {
        Assert.True(TicketWorkflow.IsAllowed(CategoryType.AccountAccess, TicketStatus.Submitted, TicketStatus.Open));
        Assert.True(TicketWorkflow.IsAllowed(CategoryType.AccountAccess, TicketStatus.Resolved, TicketStatus.Closed));
        Assert.False(TicketWorkflow.IsAllowed(CategoryType.AccountAccess, TicketStatus.Closed, TicketStatus.Open));
    }

    [Fact]
    public void OtherCategories_UseStandardWorkflow()
    {
        Assert.True(TicketWorkflow.IsAllowed(CategoryType.Hardware, TicketStatus.Open, TicketStatus.Resolved));
        Assert.True(TicketWorkflow.IsAllowed(CategoryType.Software, TicketStatus.Resolved, TicketStatus.Closed));
        Assert.True(TicketWorkflow.IsAllowed(CategoryType.Network, TicketStatus.Closed, TicketStatus.Open));
        Assert.False(TicketWorkflow.IsAllowed(CategoryType.Network, TicketStatus.Submitted, TicketStatus.Resolved));
    }
}