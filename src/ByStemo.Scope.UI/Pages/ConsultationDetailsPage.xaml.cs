using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using System.Windows.Controls;
using ByStemo.Scope.Core.Models;
using ByStemo.Scope.Data;
using ByStemo.Scope.Data.Repositories;
using ByStemo.Scope.UI.ViewModels;
using Serilog;

namespace ByStemo.Scope.UI.Pages;

public partial class ConsultationDetailsPage : Page
{
    private readonly Project _project;
    private ProjectStatus _status;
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

        ClientText.Text = project.Client?.CompanyName ?? "—";
        TypeText.Text = LabelConverter.For(project.ProjectType);
        _status = project.Status;
        StatusCombo.ItemsSource = LabelConverter.StatusFlow;
        StatusCombo.SelectedItem = project.Status;
        CreatedText.Text = project.CreatedAt.ToLocalTime().ToString("dd/MM/yyyy HH:mm");
        UpdatedText.Text = project.UpdatedAt.ToLocalTime().ToString("dd/MM/yyyy HH:mm");
        TotalText.Text = UIHelpers.FormatCurrency(project.FinalCost ?? project.EstimatedCost ?? 0m);
        MetaText.Text = $"{project.EstimatedDays ?? 0} giorni · {project.PricedFeatures.Count()} funzionalità"
            + (project.Discount > 0 ? $" · sconto {UIHelpers.FormatCurrency(project.Discount)}" : string.Empty);
        PaymentText.Text = Labels.For(project.PaymentMode);
        BudgetText.Text = project.BudgetIndicative is { } budget ? UIHelpers.FormatCurrency(budget) : "Non indicato";
        PlanSections.ItemsSource = PlanFor(project).Where(section => section.Lines.Count > 0).ToList();

        var briefs = await new QuoteRepository(_db).GetByProjectAsync(project.Id);
        BriefsList.ItemsSource = briefs.Select(quote => new BriefItem(quote)).ToList();
        NoBriefs.Visibility = briefs.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        NotesText.Text = string.IsNullOrWhiteSpace(project.Notes) ? "Nessuna nota." : project.Notes;

        FeaturesList.ItemsSource = project.ProjectFeatures.Select(pf => new
        {
            Name = pf.Feature?.Name ?? $"Funzionalità #{pf.FeatureId}",
            Priority = pf.Priority == FeaturePriority.Wont ? "Won't" : pf.Priority.ToString(),
            PriorityKey = LabelConverter.PriorityKey(pf.Priority.ToString())
        }).ToList();
    }

    private sealed record PlanLine(string Name, string Text);
    private sealed record PlanSection(string Title, List<PlanLine> Lines);

    private static IEnumerable<PlanSection> PlanFor(Project project)
    {
        yield return new("Pagine", project.Pages.Select(page =>
        {
            var features = project.ProjectFeatures.Where(pf => page.FeatureIds.Contains(pf.FeatureId)).Select(pf => pf.Feature?.Name).ToList();
            var lines = new[]
            {
                page.ToClarify ? "Da chiarire con il cliente" : null,
                page.Notes?.Trim(),
                features.Count > 0 ? $"Funzionalità: {string.Join(", ", features)}" : null
            };
            return new PlanLine(string.IsNullOrWhiteSpace(page.Name) ? "Senza nome" : page.Name,
                string.Join(Environment.NewLine, lines.Where(line => !string.IsNullOrEmpty(line))));
        }).ToList());

        yield return new("Appunti sulle funzionalità", project.ProjectFeatures.Where(pf => !string.IsNullOrWhiteSpace(pf.Notes))
            .Select(pf => new PlanLine(pf.Feature?.Name ?? string.Empty, pf.Notes!.Trim())).ToList());

        yield return new("Risposte del cliente", GuidedQuestions.For(project.ProjectType).Where(question => project.Answers.ContainsKey(question.Key))
            .Select(question => new PlanLine(question.Text, project.Answers[question.Key])).ToList());
    }

    private async void Status_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (StatusCombo.SelectedItem is not ProjectStatus status || status == _status) return;
        try
        {
            await _projects.UpdateStatusAsync(_project.Id, status);
            _status = status;
            UpdatedText.Text = DateTime.Now.ToString("dd/MM/yyyy HH:mm");
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Cambio di stato non riuscito");
            StatusCombo.SelectedItem = _status;
            MessageBox.Show("Non è stato possibile cambiare lo stato. Riprova.", "ByStemo Scope", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void OpenBrief_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: BriefItem item }) return;
        if (!File.Exists(item.Quote.PdfPath))
        {
            MessageBox.Show("Il file di questo brief non è più sul computer.", "ByStemo Scope", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        try
        {
            Process.Start(new ProcessStartInfo(item.Quote.PdfPath) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Brief non aperto");
            MessageBox.Show("Non c'è un programma per aprire i PDF.", "ByStemo Scope", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void Edit_Click(object sender, RoutedEventArgs e)
    {
        if (_project.Client == null) return;
        AppServices.Navigation.Navigate(new ConsultationPage(_project.Client, _project.Id), "Modifica consulenza", _project.Title);
    }

    private void Back_Click(object sender, RoutedEventArgs e)
        => AppServices.Navigation.Navigate(new DashboardPage(), "Dashboard", "Panoramica delle tue consulenze");
}
