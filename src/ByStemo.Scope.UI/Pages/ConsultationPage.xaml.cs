using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using ByStemo.Scope.Core.Interfaces;
using ByStemo.Scope.Core.Models;
using ByStemo.Scope.Data;
using ByStemo.Scope.Data.Repositories;
using ByStemo.Scope.Services;
using ByStemo.Scope.UI.ViewModels;
using Dapper;

namespace ByStemo.Scope.UI.Pages;

public partial class ConsultationPage : Page
{
    private static readonly string[] ConstraintKeys =
    {
        "gdpr", "accessibility", "hosting", "maintenance", "training", "migration", "seo", "performance"
    };

    private Client _client;
    private readonly DatabaseInitializer _db;
    private readonly ProjectRepository _projectRepo;
    private readonly FeatureRepository _featureRepo;
    private readonly IEstimationService _estimation;
    private readonly PdfService _pdf;
    private readonly AppSettings _settings;
    private List<FeatureItem> _allFeatureItems = new();
    private List<FeatureItem> _filteredItems = new();
    private List<ConstraintItem> _constraintItems = new();
    private readonly DispatcherTimer _saveTimer = new() { Interval = TimeSpan.FromMilliseconds(800) };

    private int _projectId;
    private bool _isSaving;
    private bool _isLoaded;

public ConsultationPage(Client client)
    {
        InitializeComponent();
        _client = client;
        _db = App.Services.GetRequiredService<DatabaseInitializer>();
        _projectRepo = new ProjectRepository(_db);
        _featureRepo = new FeatureRepository(_db);
        _estimation = App.Services.GetRequiredService<IEstimationService>();
        _pdf = App.Services.GetRequiredService<PdfService>();
        _settings = App.Services.GetRequiredService<AppSettings>();

        _saveTimer.Tick += OnSaveTimerTick;

        ClientNameText.Text = client.CompanyName;
        ClientViewTitle.Text = client.CompanyName;
        TitleBox.Text = $"Progetto {client.CompanyName}";

        foreach (ProjectType type in Enum.GetValues(typeof(ProjectType)))
            ProjectTypeCombo.Items.Add(type);

        ProjectTypeCombo.SelectedIndex = 0;

        foreach (var key in ConstraintKeys)
            _constraintItems.Add(new ConstraintItem(key, ConstraintLabel(key)));

        ConstraintsList.ItemsSource = _constraintItems;

        Loaded += async (_, _) => await LoadFeaturesAsync();
    }

public ConsultationPage(Client client, int projectId) : this(client)
        {
            _projectId = projectId;
        }

    private async Task LoadFeaturesAsync()
    {
        try
        {
            var type = ProjectTypeCombo.SelectedItem is ProjectType selectedType ? selectedType : ProjectType.Vetrina;
            var features = await _featureRepo.GetByProjectTypeAsync(type);

            _allFeatureItems = features.Select(feature =>
            {
                var existing = _allFeatureItems.FirstOrDefault(item => item.Feature.Id == feature.Id);
                return new FeatureItem(feature)
                {
                    IsSelected = existing?.IsSelected ?? feature.IsMandatory,
                    Priority = existing?.Priority ?? (feature.IsMandatory ? "Must" : "Should")
                };
            }).ToList();

            _filteredItems = new List<FeatureItem>(_allFeatureItems);
            ApplyFilter();

_isLoaded = true;
            UpdateAll();

            if (_projectId > 0)
                await ApplyExistingProjectAsync();
        }
        catch
        {
            _isLoaded = true;
        }
    }

private async Task ApplyExistingProjectAsync()
    {
        try
        {
            var project = await _projectRepo.GetByIdAsync(_projectId);
            if (project == null) return;

            if (project.Client != null) _client = project.Client;

            TitleBox.Text = project.Title;
            ClientNameText.Text = project.Client?.CompanyName ?? _client.CompanyName;
            ClientViewTitle.Text = project.Client?.CompanyName ?? _client.CompanyName;

            if (ProjectTypeCombo.Items.Contains(project.ProjectType))
                ProjectTypeCombo.SelectedItem = project.ProjectType;

            var selectedIds = project.ProjectFeatures.Select(pf => pf.FeatureId).ToHashSet();
            var priorityMap = project.ProjectFeatures.ToDictionary(pf => pf.FeatureId, pf => pf.Priority.ToString());
            foreach (var item in _allFeatureItems)
            {
                item.IsSelected = selectedIds.Contains(item.Feature.Id);
                if (priorityMap.TryGetValue(item.Feature.Id, out var pr))
                    item.Priority = pr;
            }
            ApplyFilter();

            foreach (var c in project.Constraints)
            {
                var ci = _constraintItems.FirstOrDefault(x => x.Key == c.ConstraintKey);
                if (ci != null) ci.IsIncluded = c.IsIncluded;
            }
            ConstraintsList.ItemsSource = null;
            ConstraintsList.ItemsSource = _constraintItems;

            NotesBox.Text = project.Notes ?? string.Empty;

            UpdateAll();
        }
        catch
        {
            // keep UI stable
        }
    }

    private void ProjectType_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (!_isLoaded)
            return;

        _ = LoadFeaturesAsync();
    }

    private void CategoryCombo_SelectionChanged(object sender, SelectionChangedEventArgs e) => ApplyFilter();

    private void FeatureSearch_Changed(object sender, TextChangedEventArgs e) => ApplyFilter();

    private void ApplyFilter()
    {
        var search = (FeatureSearch.Text ?? string.Empty).Trim().ToLowerInvariant();
        var category = (CategoryCombo.SelectedItem as ComboBoxItem)?.Content as string ?? "Tutte";

        _filteredItems = _allFeatureItems.Where(item =>
            (category == "Tutte" || item.Category == category) &&
            (string.IsNullOrEmpty(search) ||
             item.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
             (item.Description ?? string.Empty).Contains(search, StringComparison.OrdinalIgnoreCase))).ToList();

        FeaturesList.ItemsSource = _filteredItems;
    }

    private void OnFeatureChanged(object sender, RoutedEventArgs e) => UpdateAll();
    private void OnPriorityChanged(object sender, SelectionChangedEventArgs e) => UpdateAll();
    private void OnConstraintChanged(object sender, RoutedEventArgs e) => UpdateAll();
    private void OnInputChanged(object sender, TextChangedEventArgs e) => UpdateAll();

    private void UpdateAll()
    {
        if (!_isLoaded)
            return;

        var project = BuildProject();
        var (days, cost) = _estimation.Calculate(project, _settings);

        EstimateTotalText.Text = UIHelpers.FormatCurrency(cost);
        EstimateMetaText.Text = $"{days} giorni · {project.ProjectFeatures.Count} funzionalità selezionate";

        ClientViewFeatures.ItemsSource = project.ProjectFeatures
            .Select(pf => $"• {pf.Feature?.Name}")
            .ToList();

        ClientViewTotal.Text = UIHelpers.FormatCurrency(cost);
        ScheduleSave();
    }

    private Project BuildProject()
    {
        var project = new Project
        {
            Id = _projectId,
            ClientId = _client.Id,
            Title = string.IsNullOrWhiteSpace(TitleBox.Text)
                ? $"Progetto {_client.CompanyName}"
                : TitleBox.Text.Trim(),
            ProjectType = ProjectTypeCombo.SelectedItem is ProjectType type ? type : ProjectType.Vetrina,
            Notes = NotesBox.Text
        };

        foreach (var item in _allFeatureItems.Where(item => item.IsSelected))
        {
            project.ProjectFeatures.Add(new ProjectFeature
            {
                FeatureId = item.Feature.Id,
                Feature = item.Feature,
                Priority = Enum.Parse<FeaturePriority>(item.Priority)
            });
        }

        return project;
    }

    private void ScheduleSave()
    {
        SaveStatus.Text = "Salvataggio...";
        SaveStatus.Foreground = FindBrush("color-warning");
        _saveTimer.Stop();
        _saveTimer.Start();
    }

    private async void OnSaveTimerTick(object? sender, EventArgs e)
    {
        _saveTimer.Stop();
        await SaveAsync();
    }

    private async Task SaveAsync()
    {
        if (_isSaving)
            return;

        _isSaving = true;

        try
        {
            var project = BuildProject();
            project.Client = _client;

            if (_projectId == 0)
            {
                _projectId = await _projectRepo.InsertAsync(project);
                project.Id = _projectId;
            }

            var (days, cost) = _estimation.Calculate(project, _settings);
            project.EstimatedDays = days;
            project.EstimatedCost = cost;
            project.FinalCost = cost - project.Discount;

            await _projectRepo.UpdateAsync(project);

            var existing = await GetProjectFeatureIds(_projectId);
            foreach (var id in existing)
                await _projectRepo.RemoveFeatureAsync(id);

            foreach (var feature in project.ProjectFeatures)
            {
                feature.ProjectId = _projectId;
                await _projectRepo.AddFeatureAsync(feature);
            }

            foreach (var constraint in _constraintItems)
            {
                await _projectRepo.AddConstraintAsync(new ProjectConstraint
                {
                    ProjectId = _projectId,
                    ConstraintKey = constraint.Key,
                    IsIncluded = constraint.IsIncluded
                });
            }

            SaveStatus.Text = $"Salvato {DateTime.Now:HH:mm:ss}";
            SaveStatus.Foreground = FindBrush("color-success");
        }
        catch (Exception ex)
        {
            SaveStatus.Text = "Errore nel salvataggio";
            SaveStatus.Foreground = FindBrush("color-danger");
            Debug.WriteLine(ex);
        }
        finally
        {
            _isSaving = false;
        }
    }

    private async Task<List<int>> GetProjectFeatureIds(int projectId)
    {
        using var conn = _db.CreateConnection();
        return (await conn.QueryAsync<int>(
            "SELECT Id FROM ProjectFeatures WHERE ProjectId = @Id",
            new { Id = projectId })).ToList();
    }

    private async void GenerateBrief_Click(object sender, RoutedEventArgs e)
    {
        await SaveAsync();

        var project = BuildProject();
        project.Client = _client;
        var (days, cost) = _estimation.Calculate(project, _settings);
        project.EstimatedDays = days;
        project.EstimatedCost = cost;
        project.FinalCost = cost;
        project.Id = _projectId;

        var path = _pdf.GenerateBrief(project, _settings);
        try
        {
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch
        {
            // The PDF is still generated even if the shell cannot open it.
        }
    }

    private void ClientView_Click(object sender, RoutedEventArgs e)
    {
        var project = BuildProject();
        project.Client = _client;
        var (_, cost) = _estimation.Calculate(project, _settings);

        var features = project.ProjectFeatures
            .Select(pf => $"• {pf.Feature?.Name}")
            .ToList();

        var window = new Windows.ClientViewWindow(project.Title, features, UIHelpers.FormatCurrency(cost));
        window.ShowDialog();
    }

    private void Back_Click(object sender, RoutedEventArgs e)
    {
        AppServices.Navigation.Navigate(
            new ClientSelectionPage(),
            "Nuova consulenza",
            "Seleziona un cliente per iniziare una nuova consulenza");
    }

    private static string ConstraintLabel(string key) => key switch
    {
        "gdpr" => "Protezione dati (GDPR)",
        "accessibility" => "Accessibilità",
        "hosting" => "Hosting",
        "maintenance" => "Manutenzione",
        "training" => "Formazione",
        "migration" => "Migrazione dati",
        "seo" => "SEO",
        "performance" => "Prestazioni",
        _ => key
    };

    private static Brush FindBrush(string key)
    {
        if (Application.Current?.TryFindResource(key) is Brush brush)
            return brush;
        return Brushes.Gray;
    }
}


