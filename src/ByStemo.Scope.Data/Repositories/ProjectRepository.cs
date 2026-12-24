using ByStemo.Scope.Core.Models;
using Dapper;
using Microsoft.Data.Sqlite;
using System.Globalization;
using System.Text.Json;

namespace ByStemo.Scope.Data.Repositories;

public class ProjectRepository
{
    private readonly DatabaseInitializer _db;

    public ProjectRepository(DatabaseInitializer db) => _db = db;

    public async Task<List<Project>> GetAllAsync()
    {
        using var conn = _db.CreateConnection();
        var projects = (await conn.QueryAsync<Project>("SELECT * FROM Projects ORDER BY CreatedAt DESC")).ToList();
        foreach (var p in projects)
        {
            p.Client = await conn.QueryFirstOrDefaultAsync<Client>("SELECT * FROM Clients WHERE Id = @Id", new { Id = p.ClientId });
        }
        return projects;
    }

    public async Task<Project?> GetByIdAsync(int id)
    {
        using var conn = _db.CreateConnection();
        var project = await conn.QueryFirstOrDefaultAsync<Project>("SELECT * FROM Projects WHERE Id = @Id", new { Id = id });
        if (project == null) return null;
        project.Client = await conn.QueryFirstOrDefaultAsync<Client>("SELECT * FROM Clients WHERE Id = @Id", new { Id = project.ClientId });

        var pfs = await conn.QueryAsync<ProjectFeature>("SELECT * FROM ProjectFeatures WHERE ProjectId = @Id", new { Id = id });
        foreach (var pf in pfs)
        {
            pf.Feature = await conn.QueryFirstOrDefaultAsync<Feature>("SELECT * FROM Features WHERE Id = @Id", new { Id = pf.FeatureId });
            project.ProjectFeatures.Add(pf);
        }

        var constraints = await conn.QueryAsync<ProjectConstraint>("SELECT * FROM ProjectConstraints WHERE ProjectId = @Id", new { Id = id });
        project.Constraints.AddRange(constraints);

        project.Pages = await ReadPagesAsync(conn, id, null);
        foreach (var (key, answer) in await conn.QueryAsync<(string, string)>(
            "SELECT QuestionKey, Answer FROM ProjectAnswers WHERE ProjectId = @Id", new { Id = id }))
            project.Answers[key] = answer;

        project.QuickNotes = (await conn.QueryAsync<(string Text, string Kind, string CreatedAt)>(
                "SELECT Text, Kind, CreatedAt FROM ProjectNotes WHERE ProjectId = @Id ORDER BY Id", new { Id = id }))
            .Select(row => new QuickNote
            {
                Text = row.Text,
                Kind = Enum.Parse<NoteKind>(row.Kind),
                CreatedAt = DateTime.Parse(row.CreatedAt, CultureInfo.InvariantCulture)
            }).ToList();

        var scenarioRows = await conn.QueryAsync<(int Id, int ProjectId, string Name, string FeatureIds, int? EstimatedDays, double? EstimatedCost, string CreatedAt)>(
            "SELECT Id, ProjectId, Name, FeatureIds, EstimatedDays, EstimatedCost, CreatedAt FROM Scenarios WHERE ProjectId = @Id", new { Id = id });
        foreach (var row in scenarioRows)
        {
            var s = new Scenario
            {
                Id = row.Id,
                ProjectId = row.ProjectId,
                Name = row.Name,
                EstimatedDays = row.EstimatedDays,
                EstimatedCost = row.EstimatedCost.HasValue ? (decimal)row.EstimatedCost.Value : null,
                CreatedAt = DateTime.Parse(row.CreatedAt)
            };
            try { s.FeatureIds = JsonSerializer.Deserialize<List<int>>(row.FeatureIds) ?? new(); }
            catch { s.FeatureIds = new(); }
            project.Scenarios.Add(s);
        }

        return project;
    }

    public async Task<int> InsertAsync(Project project)
    {
        using var conn = _db.CreateConnection();
        var sql = @"INSERT INTO Projects (ClientId, Title, ProjectType, Status, BudgetIndicative, EstimatedDays, EstimatedCost, FinalCost, Discount, PaymentMode, Notes, TranscriptPath, AudioPath)
                    VALUES (@ClientId, @Title, @ProjectType, @Status, @BudgetIndicative, @EstimatedDays, @EstimatedCost, @FinalCost, @Discount, @PaymentMode, @Notes, @TranscriptPath, @AudioPath);
                    SELECT last_insert_rowid();";
        return await conn.ExecuteScalarAsync<int>(sql, new
        {
            project.ClientId, project.Title,
            ProjectType = project.ProjectType.ToString(),
            Status = project.Status.ToString(),
            project.BudgetIndicative, project.EstimatedDays, project.EstimatedCost, project.FinalCost,
            project.Discount,
            PaymentMode = project.PaymentMode?.ToString(),
            project.Notes, project.TranscriptPath, project.AudioPath
        });
    }

    public async Task UpdateAsync(Project project)
    {
        using var conn = _db.CreateConnection();
        var sql = @"UPDATE Projects SET ClientId=@ClientId, Title=@Title, ProjectType=@ProjectType, Status=@Status,
                    BudgetIndicative=@BudgetIndicative, EstimatedDays=@EstimatedDays, EstimatedCost=@EstimatedCost,
                    FinalCost=@FinalCost, Discount=@Discount, PaymentMode=@PaymentMode, Notes=@Notes,
                    TranscriptPath=@TranscriptPath, AudioPath=@AudioPath, UpdatedAt=datetime('now')
                    WHERE Id=@Id";
        await conn.ExecuteAsync(sql, new
        {
            project.Id, project.ClientId, project.Title,
            ProjectType = project.ProjectType.ToString(),
            Status = project.Status.ToString(),
            project.BudgetIndicative, project.EstimatedDays, project.EstimatedCost, project.FinalCost,
            project.Discount,
            PaymentMode = project.PaymentMode?.ToString(),
            project.Notes, project.TranscriptPath, project.AudioPath
        });
    }

    /// <summary>Replaces pages, answers and quick notes of a stored project in one go.</summary>
    public async Task SavePlanAsync(Project project)
    {
        using var conn = _db.CreateConnection();
        using var transaction = conn.BeginTransaction();
        var projectId = project.Id;
        await WritePagesAsync(conn, projectId, project.Pages, transaction);
        await conn.ExecuteAsync("DELETE FROM ProjectNotes WHERE ProjectId = @projectId", new { projectId }, transaction);
        await conn.ExecuteAsync("INSERT INTO ProjectNotes (ProjectId, Text, Kind, CreatedAt) VALUES (@projectId, @Text, @Kind, @CreatedAt)",
            project.QuickNotes.Select(note => new
            {
                projectId, note.Text, Kind = note.Kind.ToString(),
                CreatedAt = note.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)
            }), transaction);
        await conn.ExecuteAsync("DELETE FROM ProjectAnswers WHERE ProjectId = @projectId", new { projectId }, transaction);
        await conn.ExecuteAsync("INSERT INTO ProjectAnswers (ProjectId, QuestionKey, Answer) VALUES (@projectId, @Key, @Value)",
            project.Answers.Select(answer => new { projectId, answer.Key, answer.Value }), transaction);
        transaction.Commit();
    }

    private static async Task<List<ProjectPage>> ReadPagesAsync(SqliteConnection conn, int projectId, SqliteTransaction? transaction)
        => (await conn.QueryAsync<(string Name, string? Notes, bool ToClarify, string FeatureIds)>(
                "SELECT Name, Notes, ToClarify, FeatureIds FROM ProjectPages WHERE ProjectId = @projectId ORDER BY SortOrder",
                new { projectId }, transaction))
            .Select(row => new ProjectPage
            {
                Name = row.Name,
                Notes = row.Notes,
                ToClarify = row.ToClarify,
                FeatureIds = JsonSerializer.Deserialize<List<int>>(row.FeatureIds) ?? new()
            }).ToList();

    private static async Task WritePagesAsync(SqliteConnection conn, int projectId, IEnumerable<ProjectPage> pages, SqliteTransaction transaction)
    {
        await conn.ExecuteAsync("DELETE FROM ProjectPages WHERE ProjectId = @projectId", new { projectId }, transaction);
        await conn.ExecuteAsync(
            @"INSERT INTO ProjectPages (ProjectId, Name, Notes, ToClarify, FeatureIds, SortOrder)
              VALUES (@projectId, @Name, @Notes, @ToClarify, @FeatureIds, @SortOrder)",
            pages.Select((page, index) => new
            {
                projectId, page.Name, page.Notes, page.ToClarify,
                FeatureIds = JsonSerializer.Serialize(page.FeatureIds), SortOrder = index
            }), transaction);
    }

    public async Task UpdateStatusAsync(int id, ProjectStatus status)
    {
        using var conn = _db.CreateConnection();
        await conn.ExecuteAsync("UPDATE Projects SET Status = @Status, UpdatedAt = datetime('now') WHERE Id = @Id",
            new { Id = id, Status = status.ToString() });
    }

    /// <summary>Copies a project as a new draft, private features included. Returns the new id.</summary>
    public async Task<int> DuplicateAsync(int id)
    {
        using var conn = _db.CreateConnection();
        using var transaction = conn.BeginTransaction();

        var copy = await conn.ExecuteScalarAsync<int>(
            @"INSERT INTO Projects (ClientId, Title, ProjectType, Status, BudgetIndicative, EstimatedDays, EstimatedCost, FinalCost, Discount, PaymentMode, Notes)
              SELECT ClientId, Title || ' (copia)', ProjectType, @Draft, BudgetIndicative, EstimatedDays, EstimatedCost, FinalCost, Discount, PaymentMode, Notes
              FROM Projects WHERE Id = @Id;
              SELECT last_insert_rowid();", new { Id = id, Draft = ProjectStatus.Draft.ToString() }, transaction);

        var links = (await conn.QueryAsync<(int LinkId, int FeatureId, int? Owner)>(
            "SELECT pf.Id, pf.FeatureId, f.ProjectId FROM ProjectFeatures pf JOIN Features f ON f.Id = pf.FeatureId WHERE pf.ProjectId = @Id",
            new { Id = id }, transaction)).ToList();
        var copies = new Dictionary<int, int>();
        foreach (var (linkId, featureId, owner) in links)
        {
            // A private feature belongs to one project only, so the copy gets its own.
            var target = owner == null
                ? featureId
                : await conn.ExecuteScalarAsync<int>(
                    @"INSERT INTO Features (Name, Description, Category, ProjectType, EstimatedDays, BasePrice, IsMandatory, SortOrder, IsActive, ProjectId, IsCustom)
                      SELECT Name, Description, Category, ProjectType, EstimatedDays, BasePrice, IsMandatory, SortOrder, IsActive, @Copy, IsCustom
                      FROM Features WHERE Id = @FeatureId;
                      SELECT last_insert_rowid();", new { Copy = copy, FeatureId = featureId }, transaction);
            copies[featureId] = target;
            await conn.ExecuteAsync(
                @"INSERT INTO ProjectFeatures (ProjectId, FeatureId, Priority, CustomDays, CustomPrice, Notes)
                  SELECT @Copy, @Target, Priority, CustomDays, CustomPrice, Notes FROM ProjectFeatures WHERE Id = @LinkId",
                new { Copy = copy, Target = target, LinkId = linkId }, transaction);
        }

        await conn.ExecuteAsync(
            @"INSERT INTO ProjectConstraints (ProjectId, ConstraintKey, IsIncluded, Notes)
              SELECT @Copy, ConstraintKey, IsIncluded, Notes FROM ProjectConstraints WHERE ProjectId = @Id",
            new { Copy = copy, Id = id }, transaction);

        // The pages of the copy must point to its own private features.
        var pages = await ReadPagesAsync(conn, id, transaction);
        foreach (var page in pages)
            page.FeatureIds = page.FeatureIds.Select(featureId => copies.GetValueOrDefault(featureId, featureId)).ToList();
        await WritePagesAsync(conn, copy, pages, transaction);
        await conn.ExecuteAsync(
            "INSERT INTO ProjectAnswers (ProjectId, QuestionKey, Answer) SELECT @Copy, QuestionKey, Answer FROM ProjectAnswers WHERE ProjectId = @Id",
            new { Copy = copy, Id = id }, transaction);
        await conn.ExecuteAsync(
            "INSERT INTO ProjectNotes (ProjectId, Text, Kind, CreatedAt) SELECT @Copy, Text, Kind, CreatedAt FROM ProjectNotes WHERE ProjectId = @Id ORDER BY Id",
            new { Copy = copy, Id = id }, transaction);
        transaction.Commit();
        return copy;
    }

    public async Task DeleteAsync(int id)
    {
        using var conn = _db.CreateConnection();
        await conn.ExecuteAsync("DELETE FROM Projects WHERE Id = @Id", new { Id = id });
    }

    public async Task AddFeatureAsync(ProjectFeature pf)
    {
        using var conn = _db.CreateConnection();
        var sql = @"INSERT INTO ProjectFeatures (ProjectId, FeatureId, Priority, CustomDays, CustomPrice, Notes)
                    VALUES (@ProjectId, @FeatureId, @Priority, @CustomDays, @CustomPrice, @Notes);
                    SELECT last_insert_rowid();";
        pf.Id = await conn.ExecuteScalarAsync<int>(sql, new
        {
            pf.ProjectId, pf.FeatureId,
            Priority = pf.Priority.ToString(),
            pf.CustomDays, pf.CustomPrice, pf.Notes
        });
    }

    public async Task RemoveFeatureAsync(int projectFeatureId)
    {
        using var conn = _db.CreateConnection();
        await conn.ExecuteAsync("DELETE FROM ProjectFeatures WHERE Id = @Id", new { Id = projectFeatureId });
    }

    public async Task UpdateFeaturePriorityAsync(int projectFeatureId, FeaturePriority priority)
    {
        using var conn = _db.CreateConnection();
        await conn.ExecuteAsync("UPDATE ProjectFeatures SET Priority = @Priority WHERE Id = @Id",
            new { Id = projectFeatureId, Priority = priority.ToString() });
    }

    public async Task AddConstraintAsync(ProjectConstraint c)
    {
        using var conn = _db.CreateConnection();
        var sql = @"INSERT OR REPLACE INTO ProjectConstraints (ProjectId, ConstraintKey, IsIncluded, Notes)
                    VALUES (@ProjectId, @ConstraintKey, @IsIncluded, @Notes)";
        await conn.ExecuteAsync(sql, new { c.ProjectId, c.ConstraintKey, IsIncluded = c.IsIncluded ? 1 : 0, c.Notes });
    }

    public async Task AddScenarioAsync(Scenario s)
    {
        using var conn = _db.CreateConnection();
        var sql = @"INSERT INTO Scenarios (ProjectId, Name, FeatureIds, EstimatedDays, EstimatedCost)
                    VALUES (@ProjectId, @Name, @FeatureIds, @EstimatedDays, @EstimatedCost);
                    SELECT last_insert_rowid();";
        s.Id = await conn.ExecuteScalarAsync<int>(sql, new
        {
            s.ProjectId, s.Name,
            FeatureIds = JsonSerializer.Serialize(s.FeatureIds),
            s.EstimatedDays, s.EstimatedCost
        });
    }
}