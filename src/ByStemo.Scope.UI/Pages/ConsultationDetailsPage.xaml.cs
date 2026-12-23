using System;
using System.Linq;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using System.Windows.Controls;
using ByStemo.Scope.Core.Models;
using ByStemo.Scope.Data;
using ByStemo.Scope.Data.Repositories;
using ByStemo.Scope.UI.ViewModels;

namespace ByStemo.Scope.UI.Pages;

public partial class ConsultationDetailsPage : Page
{
    private readonly Project _project;
    private readonly DatabaseInitializer _db;
    private readonly ProjectRepository _projects;

    public ConsultationDetailsPage(Project project)
    {
        InitializeComponent();
        _project = project;
        _db = App.Services.GetRequiredService<DatabaseInitializer>();
        _projects = new ProjectRepository(_db);

        Loaded += (_, _) => LoadAsync();
    }

    private async void LoadAsync()
    {
        var project = await _projects.GetByIdAsync(_project.Id) ?? _project;

        TitleText.Text = project.Title;
        SubtitleText.Text = $"Dettagli della consulenza · {project.Client?.CompanyName}";
        ClientText.Text = project.Client?.CompanyName ?? "—";
        TypeText.Text = project.ProjectType.ToString();
        StatusText.Text = project.Status.ToString();
        CreatedText.Text = project.CreatedAt.ToLocalTime().ToString("dd/MM/yyyy HH:mm");
        UpdatedText.Text = project.UpdatedAt.ToLocalTime().ToString("dd/MM/yyyy HH:mm");
        TotalText.Text = UIHelpers.FormatCurrency(project.EstimatedCost ?? 0m);
        MetaText.Text = $"{project.EstimatedDays ?? 0} giorni · {project.ProjectFeatures.Count} funzionalità";
        NotesText.Text = string.IsNullOrWhiteSpace(project.Notes) ? "Nessuna nota." : project.Notes;

        FeaturesList.ItemsSource = project.ProjectFeatures.Select(pf => new
        {
            Name = pf.Feature?.Name ?? $"Funzionalità #{pf.FeatureId}",
            Priority = pf.Priority.ToString()
        }).ToList();
    }

    private void Edit_Click(object sender, RoutedEventArgs e)
    {
        if (_project.Client == null) return;
        AppServices.Navigation.Navigate(new ConsultationPage(_project.Client, _project.Id), "Modifica consulenza", _project.Title);
    }

    private void Back_Click(object sender, RoutedEventArgs e)
        => AppServices.Navigation.Navigate(new DashboardPage(), "Dashboard", "Panoramica delle tue consulenze");
}