using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using ByStemo.Scope.Core.Models;
using ByStemo.Scope.Data;
using ByStemo.Scope.Data.Repositories;
using ByStemo.Scope.Services;
using Serilog;

namespace ByStemo.Scope.UI;

/// <summary>Keeps every version of the brief, so it is always clear what the client received.</summary>
public static class BriefArchive
{
    private static string Folder(int projectId) => Path.Combine(AppPaths.DataFolder, "Brief", projectId.ToString());

    /// <summary>Creates a new version, or returns the last one when nothing has changed.</summary>
    public static async Task<Quote> CreateAsync(DatabaseInitializer db, PdfService pdf, Project project, AppSettings settings, string theme)
    {
        var quotes = new QuoteRepository(db);
        var last = (await quotes.GetByProjectAsync(project.Id)).FirstOrDefault();
        var fingerprint = Fingerprint(project, settings, theme);
        if (last != null && last.Notes == fingerprint && File.Exists(last.PdfPath))
            return last;

        var quote = new Quote
        {
            ProjectId = project.Id,
            Version = (last?.Version ?? 0) + 1,
            TotalDays = project.EstimatedDays,
            TotalCost = project.EstimatedCost,
            Discount = project.Discount,
            FinalCost = project.FinalCost,
            Notes = fingerprint
        };

        var folder = Folder(project.Id);
        Directory.CreateDirectory(folder);
        quote.PdfPath = Path.Combine(folder, $"Brief v{quote.Version} - {SafeName(project.Title)}.pdf");
        // Written aside first: a failure must not leave an empty document behind.
        var draft = quote.PdfPath + ".tmp";
        try
        {
            await Task.Run(() => pdf.GenerateBrief(project, settings, theme, draft));
            File.Move(draft, quote.PdfPath, overwrite: true);
        }
        finally
        {
            File.Delete(draft);
        }
        await quotes.InsertAsync(quote);
        return quote;
    }

    public static void DeleteFor(int projectId)
    {
        try
        {
            var folder = Folder(projectId);
            if (Directory.Exists(folder))
                Directory.Delete(folder, recursive: true);
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Brief del progetto {Id} non eliminati, forse aperti in un altro programma", projectId);
        }
    }

    private static string SafeName(string title)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var name = new string(title.Select(ch => invalid.Contains(ch) ? '-' : ch).ToArray()).Trim();
        return name.Length > 60 ? name[..60].TrimEnd() : name.TrimEnd('.');
    }

    // Everything printed on the document, date included.
    private static string Fingerprint(Project p, AppSettings s, string theme)
    {
        var content = JsonSerializer.Serialize(new
        {
            theme, Day = DateTime.Today, p.Title, p.ProjectType, p.Status, p.PaymentMode,
            p.EstimatedDays, p.EstimatedCost, p.FinalCost, p.Discount,
            Client = new { p.Client?.CompanyName, p.Client?.ContactName, p.Client?.Email, p.Client?.Phone, p.Client?.Sector },
            Features = p.ProjectFeatures.Select(f => new { f.Feature?.Name, f.Feature?.Description, f.Feature?.Category, f.Priority, f.EffectiveDays }),
            Constraints = p.Constraints.Select(c => new { c.ConstraintKey, c.IsIncluded, c.Notes }),
            s.CompanyName, s.CompanyAddress, s.CompanyVat, s.CompanyEmail, s.CompanyPhone, s.CompanyWebsite
        });
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(content)));
    }
}
