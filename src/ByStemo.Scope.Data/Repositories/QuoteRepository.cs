using ByStemo.Scope.Core.Models;
using Dapper;

namespace ByStemo.Scope.Data.Repositories;

/// <summary>Versions of the brief generated for each project.</summary>
public class QuoteRepository
{
    private readonly DatabaseInitializer _db;

    public QuoteRepository(DatabaseInitializer db) => _db = db;

    public async Task<List<Quote>> GetByProjectAsync(int projectId)
    {
        using var conn = _db.CreateConnection();
        return (await conn.QueryAsync<Quote>(
            "SELECT * FROM Quotes WHERE ProjectId = @Id ORDER BY Version DESC", new { Id = projectId })).ToList();
    }

    public async Task InsertAsync(Quote quote)
    {
        using var conn = _db.CreateConnection();
        await conn.ExecuteAsync(
            @"INSERT INTO Quotes (ProjectId, Version, TotalDays, TotalCost, Discount, FinalCost, Status, PdfPath, Notes)
              VALUES (@ProjectId, @Version, @TotalDays, @TotalCost, @Discount, @FinalCost, @Status, @PdfPath, @Notes)",
            new
            {
                quote.ProjectId, quote.Version, quote.TotalDays, quote.TotalCost, quote.Discount, quote.FinalCost,
                Status = quote.Status.ToString(), quote.PdfPath, quote.Notes
            });
    }
}
