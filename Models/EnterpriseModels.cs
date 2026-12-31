namespace C300.Models;

public class EnterpriseViewModel
{
    public List<EnterpriseTicketType> TicketTypes { get; set; } = new();
    public List<EnterpriseService> Services { get; set; } = new();
    public List<EnterpriseAsset> Assets { get; set; } = new();
    public List<EnterpriseProblem> Problems { get; set; } = new();
    public List<EnterpriseChange> Changes { get; set; } = new();
    public List<EnterpriseMaintenance> Maintenance { get; set; } = new();
    public List<EnterpriseAutomation> Automation { get; set; } = new();
}

public class EnterpriseTicketType
{
    public int Pid { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}

public class EnterpriseService
{
    public int Pid { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Category { get; set; }
    public bool IsActive { get; set; }
}

public class EnterpriseAsset
{
    public int Pid { get; set; }
    public string AssetTag { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Type { get; set; }
    public string? Status { get; set; }
    public string? Location { get; set; }
}

public class EnterpriseProblem
{
    public int Pid { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Status { get; set; }
    public string? Severity { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class EnterpriseChange
{
    public int Pid { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Status { get; set; }
    public string? Risk { get; set; }
    public DateTime? PlannedStart { get; set; }
}

public class EnterpriseMaintenance
{
    public int Pid { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateTime Start { get; set; }
    public DateTime End { get; set; }
    public bool IsActive { get; set; }
}

public class EnterpriseAutomation
{
    public int Pid { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Trigger { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}
