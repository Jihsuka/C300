using C300.Models;
using C300.Models;
using C300.Utils;
using Dapper;

namespace C300.Repos;

public class FaqRepository
{
    private readonly IConfiguration _config;

    public FaqRepository(IConfiguration config) => _config = config;

    public async Task<List<Faq>> GetAllAsync(CancellationToken ct = default)
    {
        const string sql = "SELECT * FROM FAQ ORDER BY FaqID ASC";
        var rows = await Db.QueryAsync(sql, cancellationToken: ct);
        return rows.Select(Map).ToList();
    }

    public async Task<Faq?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        const string sql = "SELECT * FROM FAQ WHERE FaqID = @Id";
        var row = await Db.QueryFirstOrDefaultAsync(sql, new { Id = id }, ct);
        return row is null ? null : Map(row);
    }

    public async Task<bool> CreateAsync(Faq faq, CancellationToken ct = default)
    {
        const string sql = @"INSERT INTO FAQ (FaqTitle, FaqDescription, FaqAnswer) VALUES (@Title, @Description, @Answer)";
        return await Db.ExecuteAsync(sql, new { faq.Title, faq.Description, faq.Answer }, ct) == 1;
    }

    public async Task<bool> UpdateAsync(Faq faq, CancellationToken ct = default)
    {
        const string sql = @"UPDATE FAQ SET FaqTitle = @Title, FaqDescription = @Description, FaqAnswer = @Answer WHERE FaqID = @Id";
        return await Db.ExecuteAsync(sql, new { faq.Title, faq.Description, faq.Answer, faq.FaqId }, ct) == 1;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct = default)
    {
        const string sql = "DELETE FROM FAQ WHERE FaqID = @Id";
        return await Db.ExecuteAsync(sql, new { Id = id }, ct) == 1;
    }

    private static Faq Map(dynamic r) => new()
    {
        FaqId = r.faqid,
        Title = r.faqtitle,
        Description = r.faqdescription,
        Answer = r.faqanswer
    };
}
