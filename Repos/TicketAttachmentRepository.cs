using C300.Models;
using C300.Utils;
using Dapper;

namespace C300.Repos;

public class TicketAttachmentRepository
{
    private readonly IConfiguration _config;
    public TicketAttachmentRepository(IConfiguration config) => _config = config;

    public async Task<List<TicketAttachment>> GetForTicketAsync(int ticketId, CancellationToken ct = default)
    {
        const string sql = "SELECT * FROM TicketAttachment WHERE TicketId = @Id ORDER BY UploadedAt ASC";
        var rows = await Db.QueryAsync(sql, new { Id = ticketId }, ct);
        return rows.Select(r => new TicketAttachment
        {
            Pid = r.pid,
            TicketId = r.ticketid,
            FileName = r.filename,
            StoredFileName = r.storedfilename,
            ContentType = r.contenttype,
            SizeBytes = r.sizebytes,
            UploadedById = r.uploadedbyid,
            UploadedAt = r.uploadedat
        }).ToList();
    }

    public async Task<TicketAttachment?> GetByIdAsync(int attachmentId, CancellationToken ct = default)
    {
        const string sql = "SELECT * FROM TicketAttachment WHERE Pid = @Id";
        var row = await Db.QueryFirstOrDefaultAsync<dynamic>(sql, new { Id = attachmentId }, ct);
        return row is null ? null : Map(row);
    }

    private static TicketAttachment Map(dynamic r) => new()
    {
        Pid = Convert.ToInt32(r.pid),
        TicketId = Convert.ToInt32(r.ticketid),
        FileName = Convert.ToString(r.filename) ?? string.Empty,
        StoredFileName = Convert.ToString(r.storedfilename) ?? string.Empty,
        ContentType = Convert.ToString(r.contenttype) ?? string.Empty,
        SizeBytes = Convert.ToInt64(r.sizebytes),
        UploadedById = Convert.ToString(r.uploadedbyid) ?? string.Empty,
        UploadedAt = (DateTime)r.uploadedat
    };

    public async Task<bool> CreateAsync(TicketAttachment a, CancellationToken ct = default)
    {
        const string sql = @"INSERT INTO TicketAttachment (TicketId, FileName, StoredFileName, ContentType, SizeBytes, UploadedById, UploadedAt)
                             VALUES (@TicketId, @FileName, @StoredFileName, @ContentType, @SizeBytes, @UploadedById, @UploadedAt)";
        return await Db.ExecuteAsync(sql, new
        {
            a.TicketId,
            a.FileName,
            a.StoredFileName,
            a.ContentType,
            a.SizeBytes,
            a.UploadedById,
            a.UploadedAt
        }, ct) == 1;
    }
}
