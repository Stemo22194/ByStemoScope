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
            ? "SELECT * FROM Features WHERE ProjectId IS NULL AND IsActive = 1 ORDER BY SortOrder, Name"
            : "SELECT * FROM Features WHERE ProjectId IS NULL ORDER BY SortOrder, Name";
        return (await conn.QueryAsync<Feature>(sql)).ToList();
    }

    /// <summary>The whole global catalogue plus the features private to one project.</summary>
    public async Task<List<Feature>> GetForProjectAsync(int projectId)
    {
        using var conn = _db.CreateConnection();
        return (await conn.QueryAsync<Feature>(
            "SELECT * FROM Features WHERE IsActive = 1 AND (ProjectId IS NULL OR ProjectId = @Id) ORDER BY SortOrder, Name",
            new { Id = projectId })).ToList();
    }

    public async Task<int> InsertAsync(Feature feature)
    {
        using var conn = _db.CreateConnection();
        var sql = @"INSERT INTO Features (Name, Description, Category, ProjectType, EstimatedDays, BasePrice, IsMandatory, SortOrder, IsActive, ProjectId, IsCustom)
                    VALUES (@Name, @Description, @Category, @ProjectType, @EstimatedDays, @BasePrice, @IsMandatory, @SortOrder, @IsActive, @ProjectId, @IsCustom);
                    SELECT last_insert_rowid();";
        return await conn.ExecuteScalarAsync<int>(sql, new
        {
            feature.Name, feature.Description,
            Category = feature.Category.ToString(),
            ProjectType = feature.ProjectType?.ToString(),
            feature.EstimatedDays, feature.BasePrice,
            IsMandatory = feature.IsMandatory ? 1 : 0,
            feature.SortOrder,
            IsActive = feature.IsActive ? 1 : 0,
            feature.ProjectId,
            IsCustom = feature.IsCustom ? 1 : 0
        });
    }

    public async Task UpdateAsync(Feature feature)
    {
        using var conn = _db.CreateConnection();
        var sql = @"UPDATE Features SET Name=@Name, Description=@Description, Category=@Category, ProjectType=@ProjectType,
                    EstimatedDays=@EstimatedDays, BasePrice=@BasePrice, IsMandatory=@IsMandatory, SortOrder=@SortOrder, IsActive=@IsActive,
                    ProjectId=@ProjectId, IsCustom=@IsCustom
                    WHERE Id=@Id";
        await conn.ExecuteAsync(sql, new
        {
            feature.Id, feature.Name, feature.Description,
            Category = feature.Category.ToString(),
            ProjectType = feature.ProjectType?.ToString(),
            feature.EstimatedDays, feature.BasePrice,
            IsMandatory = feature.IsMandatory ? 1 : 0,
            feature.SortOrder,
            IsActive = feature.IsActive ? 1 : 0,
            feature.ProjectId,
            IsCustom = feature.IsCustom ? 1 : 0
        });
    }

    public async Task RestoreAsync(int id)
    {
        using var conn = _db.CreateConnection();
        await conn.ExecuteAsync("UPDATE Features SET IsActive = 1 WHERE Id = @Id", new { Id = id });
    }

    /// <summary>
    /// Removes a feature. A private one is deleted; a global one is archived,
    /// so projects that already agreed on it keep it.
    /// </summary>
    public async Task RemoveAsync(Feature feature)
    {
        using var conn = _db.CreateConnection();
        if (feature.ProjectId == null)
        {
            await conn.ExecuteAsync("UPDATE Features SET IsActive = 0 WHERE Id = @Id", new { feature.Id });
            return;
        }

        using var transaction = conn.BeginTransaction();
        await conn.ExecuteAsync("DELETE FROM ProjectFeatures WHERE FeatureId = @Id", new { feature.Id }, transaction);
        await conn.ExecuteAsync("DELETE FROM Features WHERE Id = @Id", new { feature.Id }, transaction);
        transaction.Commit();
    }
}
