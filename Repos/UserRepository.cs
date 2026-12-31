using C300.Models;
using C300.Submissions;
using C300.Utils;
using Dapper;

namespace C300.Repos;

/// <summary>
/// Reads/writes the ITuser table.
/// </summary>
public class UserRepository
{
    private readonly IConfiguration _config;

    public UserRepository(IConfiguration config) => _config = config;

    public async Task<ApplicationUser?> GetByUserIdAsync(string userId, CancellationToken ct = default)
    {
        const string sql = @"SELECT Pid, UserId, UserPw, Email, MobileNo, NationalId, UserRole, School,
                                    LastLogin, IsAvailable, MustChangePassword, IsAccountLocked
                             FROM ITuser WHERE UserId = @UserId";
        var row = await Db.QueryFirstOrDefaultAsync(sql, new { UserId = userId }, ct);
        if (row is null) return null;
        return new ApplicationUser
        {
            Pid = row.pid,
            UserId = row.userid,
            UserPw = row.userpw,
            Email = row.email,
            MobileNo = row.mobileno,
            NationalId = row.nationalid,
            UserRole = (AppRole)Enum.Parse(typeof(AppRole), row.userrole, ignoreCase: true),
            School = row.school,
            LastLogin = row.lastlogin,
            IsAvailable = row.isavailable,
            MustChangePassword = row.mustchangepassword,
            IsAccountLocked = row.isaccountlocked
        };
    }

    public async Task<bool> ExistsByUserIdOrEmailAsync(string userId, string email, CancellationToken ct = default)
    {
        const string sql = "SELECT COUNT(*) FROM ITuser WHERE UserId = @UserId OR Email = @Email";
        var count = await Db.QueryFirstOrDefaultAsync<int>(sql, new { UserId = userId, Email = email }, ct);
        return count > 0;
    }

    public async Task<string?> GetUserIdByEmailAsync(string email, CancellationToken ct = default)
    {
        const string sql = "SELECT UserId FROM ITuser WHERE Email = @Email";
        var row = await Db.QueryFirstOrDefaultAsync(sql, new { Email = email }, ct);
        return row?.userid;
    }

    public async Task<List<ApplicationUser>> GetAllAsync(CancellationToken ct = default)
    {
        const string sql = "SELECT * FROM ITuser ORDER BY UserRole, UserId";
        var results = await Db.QueryAsync(sql, cancellationToken: ct);
        return results.Select(r => new ApplicationUser
        {
            Pid = r.pid,
            UserId = r.userid,
            UserPw = r.userpw,
            Email = r.email,
            MobileNo = r.mobileno,
            NationalId = r.nationalid,
            UserRole = (AppRole)Enum.Parse(typeof(AppRole), r.userrole, ignoreCase: true),
            School = r.school,
            LastLogin = r.lastlogin,
            IsAvailable = r.isavailable,
            MustChangePassword = r.mustchangepassword
        }).ToList();
    }

    public async Task<List<UserModel>> GetUserAndHelpdeskAsync(CancellationToken ct = default)
    {
        const string sql = @"SELECT UserId, Email, MobileNo, UserRole
                            FROM ITuser
                            WHERE UserRole = 'user' OR UserRole = 'helpdesk'
                            ORDER BY UserId";
        var rows = await Db.QueryAsync<UserModel>(sql, ct);
        return rows.ToList();
    }

    public async Task<bool> CreateAsync(ApplicationUser user, CancellationToken ct = default)
    {
        const string sql = @"INSERT INTO ITuser (UserId, UserPw, Email, MobileNo, NationalId, UserRole, School, LastLogin, IsAvailable, MustChangePassword)
                             VALUES (@UserId, @UserPw, @Email, @MobileNo, @NationalId, @UserRole, @School, @LastLogin, @IsAvailable, @MustChangePassword)";

        return await Db.ExecuteAsync(sql, new
        {
            user.UserId,
            user.UserPw,
            user.Email,
            user.MobileNo,
            user.NationalId,
            UserRole = user.UserRole.ToString(),
            user.School,
            LastLogin = DateTime.UtcNow,
            IsAvailable = user.IsAvailable,
            user.MustChangePassword
        }, ct) == 1;
    }

    public async Task<bool> DeleteAsync(string userId, CancellationToken ct = default)
    {
        const string sql = "DELETE FROM ITuser WHERE UserId = @UserId";
        return await Db.ExecuteAsync(sql, new { UserId = userId }, ct) == 1;
    }

    public async Task<bool> UpdateLastLoginAsync(string userId, CancellationToken ct = default)
    {
        const string sql = "UPDATE ITuser SET LastLogin = @Now WHERE UserId = @UserId";
        return await Db.ExecuteAsync(sql, new { Now = DateTime.UtcNow, UserId = userId }, ct) == 1;
    }

    public async Task<bool> UpdatePasswordAsync(string email, string newHash, CancellationToken ct = default)
    {
        const string sql = "UPDATE ITuser SET UserPw = @Hash WHERE Email = @Email";
        return await Db.ExecuteAsync(sql, new { Hash = newHash, Email = email }, ct) == 1;
    }

    public async Task<bool> SetAvailabilityAsync(string userId, bool available, CancellationToken ct = default)
    {
        const string sql = "UPDATE ITuser SET IsAvailable = @Available WHERE UserId = @UserId";
        return await Db.ExecuteAsync(sql, new { Available = available, UserId = userId }, ct) == 1;
    }

    public async Task<List<ApplicationUser>> GetAvailableHelpdeskAsync(IEnumerable<string> excludeIds, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(string.Join(",", excludeIds)))
        {
            const string sql = "SELECT * FROM ITuser WHERE UserRole = @Role AND IsAvailable";
            var row = await Db.QueryAsync(sql, new { Role = AppRole.Helpdesk.ToString().ToLowerInvariant() }, ct);
            return row.Select(Map).ToList();
        }

        var excludeList = excludeIds.ToList();
        const string sql2 = @"SELECT * FROM ITuser WHERE UserRole = @Role AND IsAvailable
                              AND UserId NOT IN @Exclude";
        var row2 = await Db.QueryAsync(sql2, new { Role = AppRole.Helpdesk.ToString(), Exclude = excludeList }, ct);
        return row2.Select(Map).ToList();

        static ApplicationUser Map(dynamic r) => new()
        {
            UserId = r.userid,
            UserPw = r.userpw,
            Email = r.email,
            MobileNo = r.mobileno,
            NationalId = r.nationalid,
            UserRole = (AppRole)Enum.Parse(typeof(AppRole), r.userrole, ignoreCase: true),
            School = r.school,
            IsAvailable = r.isavailable
        };
    }
}
