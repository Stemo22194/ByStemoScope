using System;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using ByStemo.Scope.Core.Models;

namespace ByStemo.Scope.UI.ViewModels;

public class DashboardProject
{
    public DashboardProject(Project project)
    {
        Project = project;
    }

    public Project Project { get; }

    public string Title => Project.Title;
    public string ClientName => Project.Client?.CompanyName ?? "Cliente non disponibile";
    public string TypeLabel => LabelConverter.For(Project.ProjectType);
    public string StatusLabel => LabelConverter.For(Project.Status);
    public string StatusSoftKey => LabelConverter.SoftKey(Project.Status);
    public string StatusDotKey => LabelConverter.DotKey(Project.Status);
    /// <summary>What the client pays: discount already taken off.</summary>
    public decimal EstimatedCost => Project.FinalCost ?? Project.EstimatedCost ?? 0m;
    public string EstimatedCostText => UIHelpers.FormatCurrency(EstimatedCost);
    public string CreatedText => Project.CreatedAt.ToLocalTime().ToString("dd/MM/yyyy");
    public string UpdatedText => Project.UpdatedAt.ToLocalTime().ToString("dd/MM/yyyy");

    public string Initials
    {
        get
        {
            var parts = ClientName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return "?";
            if (parts.Length == 1) return parts[0].Length > 1 ? parts[0][..2].ToUpperInvariant() : parts[0].ToUpperInvariant();
            return $"{parts[0][0]}{parts[1][0]}".ToUpperInvariant();
        }
    }
}

public class ClientItem
{
    public ClientItem(Client client)
    {
        Client = client;
    }

    public Client Client { get; }

    public int Id => Client.Id;
    public string CompanyName => Client.CompanyName;
    public string? ContactName => Client.ContactName;
    public string? Email => Client.Email;
    public string? Phone => Client.Phone;
    public string? Sector => Client.Sector;
    public string ContactDisplay => string.IsNullOrWhiteSpace(Client.ContactName) ? "Contatto non impostato" : Client.ContactName;
    public string CreatedText => Client.CreatedAt.ToLocalTime().ToString("dd/MM/yyyy");

    public string Initials
    {
        get
        {
            var parts = CompanyName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return "?";
            if (parts.Length == 1) return parts[0].Length > 1 ? parts[0][..2].ToUpperInvariant() : parts[0].ToUpperInvariant();
            return $"{parts[0][0]}{parts[1][0]}".ToUpperInvariant();
        }
    }
}

public class FeatureItem
{
    public FeatureItem(Feature feature)
    {
        Feature = feature;
        Priority = feature.IsMandatory ? "Must" : "Should";
    }

    public Feature Feature { get; }
    public bool IsSelected { get; set; }
    public string Name => Feature.Name;
    public string? Description => Feature.Description;
    public string Category => Feature.Category.ToString();
    public string Priority { get; set; }

    /// <summary>Notes about this feature in the open project.</summary>
    public string? Notes { get; set; }

    public bool IsMandatory => Feature.IsMandatory;

    /// <summary>Only features added by the user can be edited or removed.</summary>
    public bool IsCustom => Feature.IsCustom;

    /// <summary>Type of the open project, used to flag features borrowed from another type.</summary>
    public ProjectType CurrentType { get; set; }

    public bool IsSuggested => IsSelected || Feature.ProjectId != null
        || Feature.ProjectType == null || Feature.ProjectType == CurrentType;

    public string OriginLabel => Feature switch
    {
        { ProjectId: not null } => "Solo questo progetto",
        { IsActive: false } => "Non più a catalogo",
        { ProjectType: { } type } when type != CurrentType => LabelConverter.For(type),
        { IsCustom: true } => "Personalizzata",
        _ => string.Empty
    };
}

public class CatalogItem
{
    public CatalogItem(Feature feature) => Feature = feature;

    public Feature Feature { get; }
    public string Name => Feature.Name;
    public string? Description => Feature.Description;
    public string TypeLabel => Feature.ProjectType is { } type ? Labels.For(type) : "Tutti";
    public string CategoryLabel => Labels.For(Feature.Category);
    public string DaysText => Feature.EstimatedDays.ToString("0.##");
    public Visibility RemoveVisibility => Feature.IsActive ? Visibility.Visible : Visibility.Collapsed;
    public Visibility RestoreVisibility => Feature.IsActive ? Visibility.Collapsed : Visibility.Visible;
}

public record DocumentItem(Quote Quote)
{
    public string Title => $"{Labels.For(Quote.Kind)} v{Quote.Version}";
    public string Detail => $"{Quote.CreatedAt.ToLocalTime():dd/MM/yyyy HH:mm}"
        + (Quote.Kind == DocumentKind.Recap ? string.Empty : $" · {UIHelpers.FormatCurrency(Quote.FinalCost ?? 0m)}")
        + (Quote.SentAt is { } sent ? $" · inviato il {sent.ToLocalTime():dd/MM/yyyy HH:mm} a {Quote.SentTo}" : string.Empty);
}

public class ConstraintItem
{
    public ConstraintItem(string key, string label)
    {
        Key = key;
        Label = label;
    }

    public string Key { get; }
    public string Label { get; set; }
    public bool IsIncluded { get; set; }
}

public class StatusSummary
{
    public StatusSummary(ProjectStatus status, int count)
    {
        Label = LabelConverter.For(status);
        ColorKey = LabelConverter.DotKey(status);
        Count = count;
    }

    public string Label { get; }
    public string ColorKey { get; }
    public int Count { get; }
}

public static class UIHelpers
{
    public static string FormatCurrency(decimal value) => $"€{value:N2}";

    /// <summary>Reads an amount typed as 1.250,50, 1250.50 or €1250. Empty means zero.</summary>
    public static bool TryParseAmount(string text, out decimal value)
    {
        value = 0m;
        text = text.Replace("€", string.Empty).Replace(" ", string.Empty);
        if (text.Length == 0) return true;

        if (text.Contains(','))
            text = text.Replace(".", string.Empty).Replace(',', '.');
        else if (Regex.IsMatch(text, @"^\d{1,3}(\.\d{3})+$"))
            text = text.Replace(".", string.Empty);
        return decimal.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value);
    }
}
