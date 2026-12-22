using System;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using System.Windows.Controls;
using ByStemo.Scope.Core.Models;
using ByStemo.Scope.Data;
using ByStemo.Scope.Data.Repositories;
using ByStemo.Scope.UI.ViewModels;

namespace ByStemo.Scope.UI.Pages;

public partial class DashboardPage : Page
{
    private readonly DatabaseInitializer _db;
    private readonly ProjectRepository _projects;
    private readonly ClientRepository _clients;
    private readonly FeatureRepository _features;

    public DashboardPage()
    {
        InitializeComponent();
        _db = App.Services.GetRequiredService<DatabaseInitializer>();
        _projects = new ProjectRepository(_db);
        _clients = new ClientRepository(_db);
        _features = new FeatureRepository(_db);

        DateText.Text = DateTime.Now.ToString("dddd, dd MMMM yyyy", CultureInfo.GetCultureInfo("it-IT"));

        Loaded += async (_, _) => await LoadDataAsync();
    }

    private async Task LoadDataAsync()
    {
        try
        {
            var projects = await _projects.GetAllAsync();
            var clients = await _clients.GetAllAsync();
            var features = await _features.GetAllAsync();

            var active = projects
                .Where(p => p.Status is ProjectStatus.Draft or ProjectStatus.Proposed or ProjectStatus.InProgress)
                .ToList();
            var completed = projects.Count(p => p.Status == ProjectStatus.Completed);
            var value = active.Sum(p => p.EstimatedCost ?? 0m);

            KpiActive.Value = active.Count.ToString();
            KpiActive.Note = $"{completed} completati";
            KpiValue.Value = UIHelpers.FormatCurrency(value);
            KpiValue.Note = "Valore stimato dei progetti attivi";
            KpiClients.Value = clients.Count.ToString();
            KpiClients.Note = $"{projects.Count} consulenze registrate";
            KpiFeatures.Value = features.Count.ToString();
            KpiFeatures.Note = "Funzionalità disponibili";

            var items = projects.Select(p => new DashboardProject(p)).ToList();
            ProjectsGrid.ItemsSource = items;
            CountText.Text = $"{items.Count} {(items.Count == 1 ? "progetto" : "progetti")}";

            var order = new[]
            {
                ProjectStatus.Draft,
                ProjectStatus.Proposed,
                ProjectStatus.Accepted,
                ProjectStatus.InProgress,
                ProjectStatus.Completed,
                ProjectStatus.Rejected
            };

            var summaries = order
                .Select(status => new StatusSummary(
                    status.ToString(),
                    projects.Count(p => p.Status == status),
                    UIHelpers.FindBrush(SoftFor(status)),
                    UIHelpers.FindBrush(StrongFor(status))))
                .ToList();

            var max = Math.Max(1, summaries.Max(s => s.Count));
            foreach (var summary in summaries)
                summary.Maximum = max;

            StatusList.ItemsSource = summaries;
            EmptyState.Visibility = items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }
        catch
        {
            CountText.Text = "Dati non disponibili";
        }
    }

    private static string SoftFor(ProjectStatus status) => status switch
    {
        ProjectStatus.Draft => "color-info-soft",
        ProjectStatus.Proposed => "color-warning-soft",
        ProjectStatus.Accepted => "color-success-soft",
        ProjectStatus.InProgress => "color-accent-soft",
        ProjectStatus.Completed => "color-success-soft",
        ProjectStatus.Rejected => "color-danger-soft",
        _ => "color-surface-muted"
    };

    private static string StrongFor(ProjectStatus status) => status switch
    {
        ProjectStatus.Draft => "color-info",
        ProjectStatus.Proposed => "color-warning",
        ProjectStatus.Accepted => "color-success",
        ProjectStatus.InProgress => "color-primary",
        ProjectStatus.Completed => "color-success",
        ProjectStatus.Rejected => "color-danger",
        _ => "color-text-muted"
    };

    private void NewConsultation_Click(object sender, RoutedEventArgs e)
        => AppServices.Navigation.Navigate(new ClientSelectionPage(), "Nuova consulenza", "Seleziona un cliente per iniziare una nuova consulenza");

    private void GoClients_Click(object sender, RoutedEventArgs e)
        => AppServices.Navigation.Navigate(new ClientsPage(), "Clienti", "Rubrica e schede dei clienti");
}



