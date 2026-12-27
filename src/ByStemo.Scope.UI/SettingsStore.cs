using System;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ByStemo.Scope.Core.Models;
using ByStemo.Scope.Data;
using Dapper;
using Serilog;

namespace ByStemo.Scope.UI;

/// <summary>
/// Persists the settings in the database's Settings table. The Mailflare key is
/// encrypted with Windows DPAPI, so only the current Windows user can read it.
/// </summary>
public static class SettingsStore
{
    private const string Key = "AppSettings";

    public static AppSettings Load(DatabaseInitializer db, string databasePath)
    {
        AppSettings? settings = null;
        try
        {
            using var conn = db.CreateConnection();
            var json = conn.QueryFirstOrDefault<string>("SELECT Value FROM Settings WHERE Key = @Key", new { Key });
            if (json != null)
                settings = JsonSerializer.Deserialize<AppSettings>(json);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Lettura delle impostazioni non riuscita: uso i valori predefiniti");
        }

        // Before models existed the documents were always those of By Stemo.
        if (settings != null)
            settings.DocumentModel ??= ModelLibrary.FirstChoice(settings.CompanyName);
        settings ??= new AppSettings();
        settings.MailflareKey = Unprotect(settings.MailflareKey);
        settings.DatabasePath = databasePath;
        return settings;
    }

    /// <summary>Reads the settings again into the object the app is already using.</summary>
    public static void Reload(DatabaseInitializer db, AppSettings current)
    {
        var stored = Load(db, current.DatabasePath);
        foreach (var property in typeof(AppSettings).GetProperties())
            property.SetValue(current, property.GetValue(stored));
    }

    public static void Save(DatabaseInitializer db, AppSettings settings)
    {
        // Work on a copy: the live object keeps the readable key.
        var copy = JsonSerializer.Deserialize<AppSettings>(JsonSerializer.Serialize(settings))!;
        copy.MailflareKey = Protect(copy.MailflareKey);
        copy.DatabasePath = string.Empty;

        using var conn = db.CreateConnection();
        conn.Execute(
            @"INSERT INTO Settings (Key, Value, UpdatedAt) VALUES (@Key, @Value, datetime('now'))
              ON CONFLICT(Key) DO UPDATE SET Value = excluded.Value, UpdatedAt = excluded.UpdatedAt",
            new { Key, Value = JsonSerializer.Serialize(copy) });
    }

    private static string? Protect(string? value) => string.IsNullOrEmpty(value)
        ? null
        : Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(value), null, DataProtectionScope.CurrentUser));

    private static string? Unprotect(string? value)
    {
        if (string.IsNullOrEmpty(value)) return null;
        try
        {
            return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(value), null, DataProtectionScope.CurrentUser));
        }
        catch (Exception ex) when (ex is CryptographicException or FormatException)
        {
            Log.Warning(ex, "Chiave di Mailflare non leggibile da questo utente Windows");
            return null;
        }
    }
}
