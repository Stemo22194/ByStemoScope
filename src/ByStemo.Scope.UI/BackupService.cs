using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ByStemo.Scope.Core.Models;
using ByStemo.Scope.Data;
using Microsoft.Data.Sqlite;
using Serilog;

namespace ByStemo.Scope.UI;

/// <summary>Copies of the database: automatic, on request, and back again.</summary>
public static class BackupService
{
    private const string Prefix = "scope-backup-";

    public static string FolderFor(AppSettings settings)
        => string.IsNullOrWhiteSpace(settings.BackupPath) ? Path.Combine(AppPaths.DataFolder, "Backup") : settings.BackupPath;

    public static DateTime? LastBackup(AppSettings settings)
        => Files(settings).Select(f => (DateTime?)f.LastWriteTime).FirstOrDefault();

    public static void RunIfDue(DatabaseInitializer db, AppSettings settings)
    {
        try
        {
            var last = LastBackup(settings);
            if (last == null || DateTime.Now - last >= TimeSpan.FromDays(Math.Max(1, settings.BackupFrequencyDays)))
                Create(db, settings);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Backup automatico non riuscito");
        }
    }

    public static string Create(DatabaseInitializer db, AppSettings settings)
    {
        var folder = FolderFor(settings);
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, $"{Prefix}{DateTime.Now:yyyyMMdd-HHmmss-fff}.db");

        using (var source = db.CreateConnection())
        using (var target = new SqliteConnection($"Data Source={path};Pooling=False"))
        {
            target.Open();
            source.BackupDatabase(target);
        }

        // Only files with the app's own name are ever removed.
        foreach (var old in Files(settings).Skip(Math.Max(1, settings.BackupRetentionCount)))
            old.Delete();
        return path;
    }

    /// <summary>Replaces the current data, after saving a copy of it. Returns that copy.</summary>
    public static string Restore(DatabaseInitializer db, AppSettings settings, string file)
    {
        Validate(file);

        // Opened before the safety copy, so cleaning up old backups cannot remove it midway.
        var temp = Path.Combine(Path.GetTempPath(), $"scope-restore-{Guid.NewGuid():N}.db");
        File.Copy(file, temp);
        try
        {
            var safety = Create(db, settings);
            using (var source = new SqliteConnection($"Data Source={temp};Pooling=False"))
            using (var target = db.CreateConnection())
            {
                source.Open();
                source.BackupDatabase(target);
            }
            SqliteConnection.ClearAllPools();

            // The copy may come from an older version of the app.
            db.Initialize();
            new FeatureSeeder(db).SeedAsync().GetAwaiter().GetResult();
            return safety;
        }
        finally
        {
            File.Delete(temp);
        }
    }

    private static void Validate(string file)
    {
        try
        {
            using var conn = new SqliteConnection($"Data Source={file};Mode=ReadOnly;Pooling=False");
            conn.Open();
            using var check = new SqliteCommand("PRAGMA integrity_check", conn);
            using var tables = new SqliteCommand(
                "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name IN ('Clients', 'Projects', 'Features', 'ProjectFeatures')", conn);
            if (check.ExecuteScalar() as string == "ok" && Convert.ToInt32(tables.ExecuteScalar()) == 4)
                return;
        }
        catch (SqliteException ex)
        {
            throw new InvalidDataException("Il file non è un backup leggibile.", ex);
        }
        throw new InvalidDataException("Il file non è un backup di ByStemo Scope.");
    }

    private static List<FileInfo> Files(AppSettings settings)
    {
        var folder = new DirectoryInfo(FolderFor(settings));
        return folder.Exists
            ? folder.GetFiles(Prefix + "*.db").OrderByDescending(f => f.Name).ToList()
            : new List<FileInfo>();
    }
}
