using System;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using System.Windows.Controls;
using System.Windows.Input;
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
    private List<DashboardProject> _allProjects = new();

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

            _allProjects = projects.Select(p => new DashboardProject(p)).ToList();
            ApplyFilters();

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
            EmptyState.Visibility = _allProjects.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }
        catch
        {
            // keep UI stable
        }
    }

    private void ApplyFilters()
    {
        if (SearchBox == null || StatusFilterCombo == null || ProjectsGrid == null || EmptyState == null || _allProjects == null)
            return;
        var search = (SearchBox.Text ?? string.Empty).Trim().ToLowerInvariant();
        var statusFilter = (StatusFilterCombo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Tutti gli stati";

        var filtered = _allProjects.Where(p =>
        {
            if (!string.IsNullOrEmpty(search) &&
                !(p.Title.ToLowerInvariant().Contains(search) ||
                  p.ClientName.ToLowerInvariant().Contains(search)))
                return false;
            if (statusFilter != "Tutti gli stati" && p.StatusLabel != statusFilter)
                return false;
            return true;
        }).ToList();

        ProjectsGrid.ItemsSource = filtered;
        EmptyState.Visibility = filtered.Count == 0 && _allProjects.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => ApplyFilters();

    private void StatusFilter_SelectionChanged(object sender, SelectionChangedEventArgs e) => ApplyFilters();

    private void KpiActive_Click(object sender, MouseButtonEventArgs e) => SetStatusFilter("InProgress");
    private void KpiValue_Click(object sender, MouseButtonEventArgs e) => SetStatusFilter("Tutti gli stati");
    private void KpiClients_Click(object sender, MouseButtonEventArgs e) => GoClients_Click(sender, new RoutedEventArgs());
    private void KpiFeatures_Click(object sender, MouseButtonEventArgs e) { }

    private void SetStatusFilter(string status)
    {
        foreach (ComboBoxItem item in StatusFilterCombo.Items)
        {
            if (item.Content?.ToString() == status)
            {
                StatusFilterCombo.SelectedItem = item;
                return;
            }
        }
        StatusFilterCombo.SelectedIndex = 0;
    }

    private async void ViewDetails_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.Tag is not int id) return;
        var project = await _projects.GetByIdAsync(id);
        if (project == null) return;
        AppServices.Navigation.Navigate(new ConsultationDetailsPage(project), "Dettagli consulenza", project.Title);
    }

    private void EditProject_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.Tag is not int id) return;
        var dp = _allProjects.FirstOrDefault(p => p.Project.Id == id);
        if (dp == null) return;
        var client = dp.Project.Client;
        if (client == null) return;
        AppServices.Navigation.Navigate(new ConsultationPage(client, id), "Modifica consulenza", dp.Project.Title);
    }

    private async void DeleteProject_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.Tag is not int id) return;
        var result = MessageBox.Show("Eliminare questa consulenza? L'operazione non è reversibile.",
            "Conferma eliminazione", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (result != MessageBoxResult.Yes) return;
        await _projects.DeleteAsync(id);
        await LoadDataAsync();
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