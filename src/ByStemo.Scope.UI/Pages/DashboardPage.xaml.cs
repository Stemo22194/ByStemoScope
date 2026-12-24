using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Microsoft.Win32;
using Serilog;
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
                .Where(p => IsActive(p.Status))
                .ToList();
            var completed = projects.Count(p => p.Status == ProjectStatus.Completed);
            var value = active.Sum(p => p.FinalCost ?? p.EstimatedCost ?? 0m);

            KpiActive.Value = active.Count.ToString();
            KpiActive.Note = completed == 1 ? "1 completato" : $"{completed} completati";
            ValueText.Text = UIHelpers.FormatCurrency(value);
            KpiClients.Value = clients.Count.ToString();
            KpiClients.Note = projects.Count == 1 ? "1 consulenza" : $"{projects.Count} consulenze";
            KpiFeatures.Value = features.Count.ToString();
            KpiFeatures.Note = "a catalogo";

            _allProjects = projects.Select(p => new DashboardProject(p)).ToList();
            ApplyFilters();

            var summaries = LabelConverter.StatusFlow
                .Select(status => new StatusSummary(status, projects.Count(p => p.Status == status)))
                .ToList();

            TotalProjectsText.Text = projects.Count == 1 ? "1 progetto" : $"{projects.Count} progetti";
            RenderStatusBar(summaries);
            StatusList.ItemsSource = summaries;
        }
        catch
        {
            // keep UI stable
        }
    }

    private static bool IsActive(ProjectStatus status)
        => status is ProjectStatus.Draft or ProjectStatus.Proposed or ProjectStatus.InProgress;

    private void RenderStatusBar(List<StatusSummary> summaries)
    {
        StatusStrip.ColumnDefinitions.Clear();
        StatusStrip.Children.Clear();

        foreach (var summary in summaries.Where(s => s.Count > 0))
        {
            var segment = new Border { Margin = new Thickness(StatusStrip.Children.Count == 0 ? 0 : 2, 0, 0, 0), ToolTip = $"{summary.Label}: {summary.Count}" };
            segment.SetResourceReference(Border.BackgroundProperty, summary.ColorKey);
            Grid.SetColumn(segment, StatusStrip.ColumnDefinitions.Count);
            StatusStrip.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(summary.Count, GridUnitType.Star) });
            StatusStrip.Children.Add(segment);
        }

        StatusBarEmpty.Visibility = StatusStrip.Children.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ApplyFilters()
    {
        // Selection events fire while the page is still being built.
        if (!IsInitialized)
            return;

        var search = SearchBox.Text.Trim();
        var status = (StatusFilterCombo.SelectedItem as ComboBoxItem)?.Tag as string ?? "all";

        var filtered = _allProjects.Where(p =>
            (search.Length == 0 ||
             p.Title.Contains(search, StringComparison.CurrentCultureIgnoreCase) ||
             p.ClientName.Contains(search, StringComparison.CurrentCultureIgnoreCase)) &&
            (status == "all" ||
             (status == "active" ? IsActive(p.Project.Status) : p.Project.Status.ToString() == status))).ToList();

        ProjectsGrid.ItemsSource = filtered;
        EmptyState.Visibility = _allProjects.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        NoResults.Visibility = filtered.Count == 0 && _allProjects.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => ApplyFilters();

    private void StatusFilter_SelectionChanged(object sender, SelectionChangedEventArgs e) => ApplyFilters();

    // Narrow windows keep the project name readable; both values stay in the details page.
    private void ProjectsGrid_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        var visibility = e.NewSize.Width < 860 ? Visibility.Collapsed : Visibility.Visible;
        TypeColumn.Visibility = visibility;
        CreatedColumn.Visibility = visibility;
    }

    private void KpiActive_Click(object sender, RoutedEventArgs e)
        => StatusFilterCombo.SelectedItem = StatusFilterCombo.Items.Cast<ComboBoxItem>().First(i => (string)i.Tag == "active");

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

    private void Status_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: DashboardProject item } pill) return;

        var menu = new ContextMenu { PlacementTarget = pill, Placement = PlacementMode.Bottom, HorizontalOffset = -14 };
        foreach (var status in LabelConverter.StatusFlow)
        {
            var option = new MenuItem
            {
                Header = status,
                HeaderTemplate = (DataTemplate)FindResource("StatusOption"),
                IsChecked = status == item.Project.Status
            };
            option.Click += async (_, _) => await ChangeStatusAsync(item.Project, status);
            menu.Items.Add(option);
        }
        menu.IsOpen = true;
    }

    private async Task ChangeStatusAsync(Project project, ProjectStatus status)
    {
        if (project.Status == status) return;
        try
        {
            await _projects.UpdateStatusAsync(project.Id, status);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Cambio di stato non riuscito");
            MessageBox.Show("Non è stato possibile cambiare lo stato. Riprova.", "ByStemo Scope", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        await LoadDataAsync();
    }

    private async void Duplicate_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: DashboardProject { Project: { Client: { } client } project } }) return;
        try
        {
            var copy = await _projects.DuplicateAsync(project.Id);
            AppServices.Navigation.Navigate(new ConsultationPage(client, copy), "Modifica consulenza", $"{project.Title} (copia)");
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Duplicazione non riuscita");
            MessageBox.Show("Non è stato possibile duplicare la consulenza. Riprova.", "ByStemo Scope", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    // Exports what the list shows, in the same order.
    private void Export_Click(object sender, RoutedEventArgs e)
    {
        var projects = ProjectsGrid.Items.OfType<DashboardProject>().Select(p => p.Project).ToList();
        if (projects.Count == 0)
        {
            MessageBox.Show("Non ci sono progetti da esportare.", "ByStemo Scope", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var dialog = new SaveFileDialog { FileName = $"Progetti {DateTime.Now:yyyy-MM-dd}.csv", Filter = "File CSV per Excel|*.csv", DefaultExt = ".csv" };
        if (dialog.ShowDialog(Window.GetWindow(this)) != true) return;
        try
        {
            ProjectExport.Write(dialog.FileName, projects);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Warning(ex, "Esportazione non riuscita");
            MessageBox.Show("Non è stato possibile salvare il file. Se è aperto in Excel, chiudilo e riprova.", "ByStemo Scope", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private async void DeleteProject_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.Tag is not int id) return;
        var result = MessageBox.Show("Eliminare questa consulenza e i suoi brief? L'operazione non è reversibile.",
            "Conferma eliminazione", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (result != MessageBoxResult.Yes) return;
        await _projects.DeleteAsync(id);
        DocumentArchive.DeleteFor(id);
        await LoadDataAsync();
    }

    private void NewConsultation_Click(object sender, RoutedEventArgs e)
        => AppServices.Navigation.Navigate(new ClientSelectionPage(), "Nuova consulenza", "Seleziona un cliente per iniziare una nuova consulenza");

    private void GoClients_Click(object sender, RoutedEventArgs e)
        => AppServices.Navigation.Navigate(new ClientsPage(), "Clienti", "Rubrica e schede dei clienti");
}
