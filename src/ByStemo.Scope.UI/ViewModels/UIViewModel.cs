using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using ByStemo.Scope.Core.Models;

namespace ByStemo.Scope.UI.ViewModels;

public class DashboardProject
{
    private static readonly Brush[] AvatarPalette =
    {
        FindBrush("color-accent"), FindBrush("color-success"), FindBrush("color-warning"),
        FindBrush("color-info"), FindBrush("color-primary"), FindBrush("color-danger")
    };

    public DashboardProject(Project project)
    {
        Project = project;
        StatusBrush = FindBrush(SoftForStatus(project.Status));
        StatusForeground = FindBrush(StrongForStatus(project.Status));
        AvatarBrush = AvatarPalette[Math.Abs(StringComparer.OrdinalIgnoreCase.GetHashCode(ClientName)) % AvatarPalette.Length];
        AvatarForeground = Brushes.White;
    }

    public Project Project { get; }

    public string Title => Project.Title;
    public string ClientName => Project.Client?.CompanyName ?? "Cliente non disponibile";
    public string TypeLabel => Project.ProjectType.ToString();
    public string StatusLabel => Project.Status.ToString();
    public Brush StatusBrush { get; }
    public Brush StatusForeground { get; }
    public decimal EstimatedCost => Project.EstimatedCost ?? 0m;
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

    public Brush AvatarBrush { get; }
    public Brush AvatarForeground { get; }

    private static string SoftForStatus(ProjectStatus status) => status switch
    {
        ProjectStatus.Draft => "color-info-soft",
        ProjectStatus.Proposed => "color-warning-soft",
        ProjectStatus.Accepted => "color-success-soft",
        ProjectStatus.InProgress => "color-accent-soft",
        ProjectStatus.Completed => "color-success-soft",
        ProjectStatus.Rejected => "color-danger-soft",
        _ => "color-surface-muted"
    };

    private static string StrongForStatus(ProjectStatus status) => status switch
    {
        ProjectStatus.Draft => "color-info",
        ProjectStatus.Proposed => "color-warning",
        ProjectStatus.Accepted => "color-success",
        ProjectStatus.InProgress => "color-primary",
        ProjectStatus.Completed => "color-success",
        ProjectStatus.Rejected => "color-danger",
        _ => "color-text-muted"
    };

    private static Brush FindBrush(string key)
    {
        if (Application.Current?.TryFindResource(key) is Brush brush)
            return brush;
        return Brushes.Gray;
    }
}

public class ClientItem
{
    private static readonly Brush[] AvatarPalette =
    {
        FindBrush("color-accent"), FindBrush("color-success"), FindBrush("color-warning"),
        FindBrush("color-info"), FindBrush("color-primary"), FindBrush("color-danger")
    };

    public ClientItem(Client client)
    {
        Client = client;
        AvatarBrush = AvatarPalette[Math.Abs(StringComparer.OrdinalIgnoreCase.GetHashCode(client.CompanyName)) % AvatarPalette.Length];
        AvatarForeground = Brushes.White;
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

    public Brush AvatarBrush { get; }
    public Brush AvatarForeground { get; }

    private static Brush FindBrush(string key)
    {
        if (Application.Current?.TryFindResource(key) is Brush brush)
            return brush;
        return Brushes.Gray;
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

    public Brush PriorityBrush => UIHelpers.FindBrush(Priority switch
    {
        "Must" => "color-danger-soft",
        "Should" => "color-warning-soft",
        "Could" => "color-info-soft",
        _ => "color-surface-muted"
    });

    public Brush PriorityForeground => UIHelpers.FindBrush(Priority switch
    {
        "Must" => "color-danger",
        "Should" => "color-warning",
        "Could" => "color-info",
        _ => "color-text-muted"
    });

    public bool IsMandatory => Feature.IsMandatory;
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
    public StatusSummary(string label, int count, Brush brush, Brush foreground)
    {
        Label = label;
        Count = count;
        Brush = brush;
        Foreground = foreground;
        Maximum = 1;
    }

    public string Label { get; }
    public int Count { get; set; }
    public string CountLabel => $"{Count} {(Count == 1 ? "progetto" : "progetti")}";
    public Brush Brush { get; }
    public Brush Foreground { get; }
    public double Maximum { get; set; }
}

public static class UIHelpers
{
    public static Brush FindBrush(string key)
    {
        if (Application.Current?.TryFindResource(key) is Brush brush)
            return brush;
        return Brushes.Gray;
    }

    public static string FormatCurrency(decimal value) => $"€{value:N2}";
}


