using ByStemo.Scope.Core.Models;
using Dapper;
using Microsoft.Data.Sqlite;

namespace ByStemo.Scope.Data.Repositories;

public class FeatureRepository
{
    private readonly DatabaseInitializer _db;

    public FeatureRepository(DatabaseInitializer db) => _db = db;

    public async Task<List<Feature>> GetAllAsync(bool activeOnly = true)
    {
        using var conn = _db.CreateConnection();
        var sql = activeOnly
            ? "SELECT * FROM Features WHERE IsActive = 1 ORDER BY SortOrder, Name"
            : "SELECT * FROM Features ORDER BY SortOrder, Name";
        return (await conn.QueryAsync<Feature>(sql)).ToList();
    }

    public async Task<List<Feature>> GetByProjectTypeAsync(ProjectType type)
    {
        using var conn = _db.CreateConnection();
        return (await conn.QueryAsync<Feature>(
            "SELECT * FROM Features WHERE IsActive = 1 AND (ProjectType IS NULL OR ProjectType = @Type) ORDER BY SortOrder, Name",
            new { Type = type.ToString() })).ToList();
    }

    public async Task<int> InsertAsync(Feature feature)
    {
        using var conn = _db.CreateConnection();
        var sql = @"INSERT INTO Features (Name, Description, Category, ProjectType, EstimatedDays, BasePrice, IsMandatory, SortOrder, IsActive)
                    VALUES (@Name, @Description, @Category, @ProjectType, @EstimatedDays, @BasePrice, @IsMandatory, @SortOrder, @IsActive);
                    SELECT last_insert_rowid();";
        return await conn.ExecuteScalarAsync<int>(sql, new
        {
            feature.Name, feature.Description,
            Category = feature.Category.ToString(),
            ProjectType = feature.ProjectType?.ToString(),
            feature.EstimatedDays, feature.BasePrice,
            IsMandatory = feature.IsMandatory ? 1 : 0,
            feature.SortOrder,
            IsActive = feature.IsActive ? 1 : 0
        });
    }

    public async Task UpdateAsync(Feature feature)
    {
        using var conn = _db.CreateConnection();
        var sql = @"UPDATE Features SET Name=@Name, Description=@Description, Category=@Category, ProjectType=@ProjectType,
                    EstimatedDays=@EstimatedDays, BasePrice=@BasePrice, IsMandatory=@IsMandatory, SortOrder=@SortOrder, IsActive=@IsActive
                    WHERE Id=@Id";
        await conn.ExecuteAsync(sql, new
        {
            feature.Id, feature.Name, feature.Description,
            Category = feature.Category.ToString(),
            ProjectType = feature.ProjectType?.ToString(),
            feature.EstimatedDays, feature.BasePrice,
            IsMandatory = feature.IsMandatory ? 1 : 0,
            feature.SortOrder,
            IsActive = feature.IsActive ? 1 : 0
        });
    }

    public async Task DeleteAsync(int id)
    {
        using var conn = _db.CreateConnection();
        await conn.ExecuteAsync("DELETE FROM Features WHERE Id = @Id", new { Id = id });
    }
}