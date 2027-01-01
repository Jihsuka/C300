using C300.Models;
using C300.Utils;

namespace C300.Repos;

public class EnterpriseRepository
{
    public async Task<List<EnterpriseService>> GetServicesAsync(CancellationToken cancellationToken = default)
    {
        var rows = await Db.QueryAsync<dynamic>(
            @"SELECT Pid, Name, Description, Category, IsActive FROM ServiceCatalog WHERE IsActive ORDER BY Name",
            new { },
            cancellationToken);
        return rows.Select(MapService).ToList();
    }

    public async Task<EnterpriseViewModel> GetAsync(CancellationToken cancellationToken = default)
    {
        var ticketTypes = await Db.QueryAsync<dynamic>(
            @"SELECT Pid, Name, IsActive FROM TicketType ORDER BY Name",
            new { },
            cancellationToken);
        var services = await Db.QueryAsync<dynamic>(
            @"SELECT Pid, Name, Description, Category, IsActive FROM ServiceCatalog ORDER BY Name",
            new { },
            cancellationToken);
        var assets = await Db.QueryAsync<dynamic>(
            @"SELECT Pid, AssetTag, Name, Type, Status, Location FROM Asset ORDER BY AssetTag",
            new { },
            cancellationToken);
        var problems = await Db.QueryAsync<dynamic>(
            @"SELECT Pid, Title, Status, Severity, CreatedAt FROM Problem ORDER BY CreatedAt DESC",
            new { },
            cancellationToken);
        var changes = await Db.QueryAsync<dynamic>(
            @"SELECT Pid, Title, Status, Risk, PlannedStart FROM ChangeRequest ORDER BY CreatedAt DESC",
            new { },
            cancellationToken);
        var maintenance = await Db.QueryAsync<dynamic>(
            @"SELECT Pid, Title, Start, EndTime, IsActive FROM MaintenanceWindow ORDER BY Start",
            new { },
            cancellationToken);
        var automation = await Db.QueryAsync<dynamic>(
            @"SELECT Pid, Name, Trigger, Action, IsActive FROM AutomationRule ORDER BY Name",
            new { },
            cancellationToken);

        return new EnterpriseViewModel
        {
            TicketTypes = ticketTypes.Select(MapTicketType).ToList(),
            Services = services.Select(MapService).ToList(),
            Assets = assets.Select(MapAsset).ToList(),
            Problems = problems.Select(MapProblem).ToList(),
            Changes = changes.Select(MapChange).ToList(),
            Maintenance = maintenance.Select(MapMaintenance).ToList(),
            Automation = automation.Select(MapAutomation).ToList()
        };
    }

    private static EnterpriseTicketType MapTicketType(dynamic row) => new()
    {
        Pid = Convert.ToInt32(row.pid),
        Name = Convert.ToString(row.name) ?? string.Empty,
        IsActive = Convert.ToBoolean(row.isactive)
    };

    private static EnterpriseService MapService(dynamic row) => new()
    {
        Pid = Convert.ToInt32(row.pid),
        Name = Convert.ToString(row.name) ?? string.Empty,
        Description = Convert.ToString(row.description),
        Category = Convert.ToString(row.category),
        IsActive = Convert.ToBoolean(row.isactive)
    };

    private static EnterpriseAsset MapAsset(dynamic row) => new()
    {
        Pid = Convert.ToInt32(row.pid),
        AssetTag = Convert.ToString(row.assettag) ?? string.Empty,
        Name = Convert.ToString(row.name) ?? string.Empty,
        Type = Convert.ToString(row.type),
        Status = Convert.ToString(row.status),
        Location = Convert.ToString(row.location)
    };

    private static EnterpriseProblem MapProblem(dynamic row) => new()
    {
        Pid = Convert.ToInt32(row.pid),
        Title = Convert.ToString(row.title) ?? string.Empty,
        Status = Convert.ToString(row.status),
        Severity = Convert.ToString(row.severity),
        CreatedAt = (DateTime)row.createdat
    };

    private static EnterpriseChange MapChange(dynamic row) => new()
    {
        Pid = Convert.ToInt32(row.pid),
        Title = Convert.ToString(row.title) ?? string.Empty,
        Status = Convert.ToString(row.status),
        Risk = Convert.ToString(row.risk),
        PlannedStart = row.plannedstart is null or DBNull ? null : (DateTime)row.plannedstart
    };

    private static EnterpriseMaintenance MapMaintenance(dynamic row) => new()
    {
        Pid = Convert.ToInt32(row.pid),
        Title = Convert.ToString(row.title) ?? string.Empty,
        Start = (DateTime)row.start,
        End = (DateTime)row.endtime,
        IsActive = Convert.ToBoolean(row.isactive)
    };

    private static EnterpriseAutomation MapAutomation(dynamic row) => new()
    {
        Pid = Convert.ToInt32(row.pid),
        Name = Convert.ToString(row.name) ?? string.Empty,
        Trigger = Convert.ToString(row.trigger) ?? string.Empty,
        Action = Convert.ToString(row.action) ?? string.Empty,
        IsActive = Convert.ToBoolean(row.isactive)
    };
}
