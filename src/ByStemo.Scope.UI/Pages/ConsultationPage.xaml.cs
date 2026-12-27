using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using System.Windows.Controls;
using System.Windows.Threading;
using ByStemo.Scope.Core.Interfaces;
using ByStemo.Scope.Core.Models;
using ByStemo.Scope.Data;
using ByStemo.Scope.Data.Repositories;
using ByStemo.Scope.Services;
using ByStemo.Scope.UI.ViewModels;
using Dapper;
using Serilog;

namespace ByStemo.Scope.UI.Pages;

public partial class ConsultationPage : Page
{
    private static readonly string[] ConstraintKeys =
    {
        "gdpr", "accessibility", "hosting", "maintenance", "training", "migration", "seo", "performance"
    };

    private static readonly PaymentMode?[] PaymentModes =
    {
        null, PaymentMode.Upfront, PaymentMode.Milestone, PaymentMode.Installments
    };

    private sealed record FeatureSource(string Label, Func<FeatureItem, bool> Matches)
    {
        public override string ToString() => Label;
    }

    private Client _client;
    private readonly DatabaseInitializer _db;
    private readonly ProjectRepository _projectRepo;
    private readonly FeatureRepository _featureRepo;
    private readonly IEstimationService _estimation;
    private readonly PdfService _pdf;
    private readonly ModelLibrary _models;
    private readonly AppSettings _settings;
    private List<FeatureItem> _allFeatureItems = new();
    private List<FeatureItem> _filteredItems = new();
    private List<ConstraintItem> _constraintItems = new();
    private readonly DispatcherTimer _saveTimer = new() { Interval = TimeSpan.FromMilliseconds(800) };

    private int _projectId;
    private Project? _existing;
    private decimal _discount;
    private bool _isSaving;
    private bool _isLoaded;
    private Window? _window;

public ConsultationPage(Client client)
    {
        InitializeComponent();
        _client = client;
        _db = App.Services.GetRequiredService<DatabaseInitializer>();
        _projectRepo = new ProjectRepository(_db);
        _featureRepo = new FeatureRepository(_db);
        _estimation = App.Services.GetRequiredService<IEstimationService>();
        _pdf = App.Services.GetRequiredService<PdfService>();
        _models = App.Services.GetRequiredService<ModelLibrary>();
        _settings = App.Services.GetRequiredService<AppSettings>();

        _saveTimer.Tick += OnSaveTimerTick;
        ShowDocumentKind();

        ClientNameText.Text = client.CompanyName;
        TitleBox.Text = $"Progetto {client.CompanyName}";

        foreach (ProjectType type in Enum.GetValues(typeof(ProjectType)))
            ProjectTypeCombo.Items.Add(type);

        ProjectTypeCombo.SelectedIndex = 0;

        StatusCombo.ItemsSource = LabelConverter.StatusFlow;
        StatusCombo.SelectedItem = ProjectStatus.Draft;

        PaymentCombo.ItemsSource = PaymentModes.Select(Labels.For).ToList();
        PaymentCombo.SelectedIndex = 0;

        SourceCombo.ItemsSource = new List<FeatureSource>
        {
            new("Consigliate", item => item.IsSuggested),
            new("Tutto il catalogo", _ => true),
            new("Selezionate", item => item.IsSelected),
            new("Personalizzate", item => item.IsCustom)
        }.Concat(Enum.GetValues<ProjectType>()
            .Where(type => type != ProjectType.Custom)
            .Select(type => new FeatureSource(LabelConverter.For(type), item => item.Feature.ProjectType == type)))
        .ToList();
        SourceCombo.SelectedIndex = 0;

        foreach (var key in ConstraintKeys)
            _constraintItems.Add(new ConstraintItem(key, Labels.ForConstraint(key)));

        ConstraintsList.ItemsSource = _constraintItems;

        Loaded += async (_, _) => await LoadAsync();
        Loaded += (_, _) =>
        {
            _window = Window.GetWindow(this);
            if (_window != null) _window.Closing += SavePending;
        };
        Unloaded += (sender, e) =>
        {
            if (_window != null) _window.Closing -= SavePending;
            _sendCountdown?.Cancel();
            SavePending(sender, e);
        };
    }

public ConsultationPage(Client client, int projectId) : this(client)
        {
            _projectId = projectId;
        }

    private async Task LoadAsync()
    {
        if (_isLoaded)
            return;

        try
        {
            if (_projectId > 0)
            {
                _existing = await _projectRepo.GetByIdAsync(_projectId)
                    ?? throw new InvalidOperationException($"Progetto {_projectId} non trovato");
                ShowExisting(_existing);
            }

            await LoadFeaturesAsync();
            LoadPlan();
            await ShowLastSentAsync();
        }
        catch (Exception ex)
        {
            // _isLoaded stays false: autosave must never overwrite a project that was not read.
            Log.Error(ex, "Caricamento della consulenza non riuscito");
            SaveStatus.Text = "Errore di caricamento";
            SaveStatus.SetResourceReference(TextBlock.ForegroundProperty, "color-danger");
            return;
        }

        _isLoaded = true;
        RefreshEstimate();

        // A new consultation is stored right away; opening an existing one changes nothing.
        if (_existing == null)
            ScheduleSave();
    }

    private void ShowExisting(Project project)
    {
        if (project.Client != null)
            _client = project.Client;

        TitleBox.Text = project.Title;
        ClientNameText.Text = _client.CompanyName;
        ProjectTypeCombo.SelectedItem = project.ProjectType;
        StatusCombo.SelectedItem = project.Status;
        NotesBox.Text = project.Notes ?? string.Empty;
        PaymentCombo.SelectedIndex = Array.IndexOf(PaymentModes, project.PaymentMode);
        _budget = project.BudgetIndicative;
        BudgetBox.Text = _budget?.ToString("0.##") ?? string.Empty;
        _discount = project.Discount;
        DiscountBox.Text = _discount == 0 ? string.Empty : _discount.ToString("0.##");

        foreach (var constraint in project.Constraints)
        {
            var item = _constraintItems.FirstOrDefault(x => x.Key == constraint.ConstraintKey);
            if (item != null) item.IsIncluded = constraint.IsIncluded;
        }
        ConstraintsList.ItemsSource = null;
        ConstraintsList.ItemsSource = _constraintItems;
    }

    private ProjectType CurrentType
        => ProjectTypeCombo.SelectedItem is ProjectType type ? type : ProjectType.Vetrina;

    private async Task LoadFeaturesAsync()
    {
        var features = await _featureRepo.GetForProjectAsync(_projectId);

        // Agreed features no longer in the catalogue must stay visible, or saving would drop them.
        if (_existing != null)
            features.AddRange(_existing.ProjectFeatures
                .Where(pf => pf.Feature != null && features.All(f => f.Id != pf.FeatureId))
                .Select(pf => pf.Feature!)
                .ToList());

        _allFeatureItems = features.Select(feature =>
        {
            var item = new FeatureItem(feature);
            if (_existing == null)
            {
                item.IsSelected = feature.IsMandatory && feature.ProjectType == CurrentType;
            }
            else if (_existing.ProjectFeatures.FirstOrDefault(pf => pf.FeatureId == feature.Id) is { } saved)
            {
                item.IsSelected = true;
                item.Priority = saved.Priority.ToString();
                item.Notes = saved.Notes;
            }
            return item;
        }).ToList();

        ApplyFilter();
    }

    // Swaps the standard set of the old type for that of the new one; anything else the user picked stays.
    private void ProjectType_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (!_isLoaded || e.RemovedItems.Count == 0)
            return;

        var previous = (ProjectType)e.RemovedItems[0]!;
        foreach (var item in _allFeatureItems.Where(item => item.IsMandatory))
        {
            if (item.Feature.ProjectType == previous) item.IsSelected = false;
            else if (item.Feature.ProjectType == CurrentType) item.IsSelected = true;
        }

        ApplyFilter();
        BuildQuestions();
        ShowPageIdeas();
        UpdateAll();
        RefreshSection();
    }

    private void OnStatusChanged(object sender, SelectionChangedEventArgs e) => UpdateAll();

    private async void AddFeature_Click(object sender, RoutedEventArgs e)
    {
        if (!_isLoaded || !await EnsureStoredAsync())
            return;

        var dialog = new Windows.FeatureDialog(_projectId) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true)
            await AddFeatureAsync(dialog.Result!);
    }

    private async Task AddFeatureAsync(Feature feature)
    {
        try
        {
            feature.Id = await _featureRepo.InsertAsync(feature);
        }
        catch (Exception ex)
        {
            ShowFeatureError(ex);
            return;
        }

        _allFeatureItems.Add(new FeatureItem(feature) { IsSelected = true });

        // Make sure the new entry is on screen whatever filter was active.
        FeatureSearch.Text = string.Empty;
        CategoryCombo.SelectedIndex = 0;
        SourceCombo.SelectedIndex = 0;
        ApplyFilter();
        UpdateAll();
        FeaturesScroll.ScrollToEnd();
    }

    private async void EditFeature_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: FeatureItem item })
            return;

        var dialog = new Windows.FeatureDialog(_projectId, item.Feature) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true)
            await EditFeatureAsync(item, dialog.Result!);
    }

    private async Task EditFeatureAsync(FeatureItem item, Feature feature)
    {
        try
        {
            await _featureRepo.UpdateAsync(feature);
        }
        catch (Exception ex)
        {
            ShowFeatureError(ex);
            return;
        }

        _allFeatureItems[_allFeatureItems.IndexOf(item)] =
            new FeatureItem(feature) { IsSelected = item.IsSelected, Priority = item.Priority, Notes = item.Notes };
        ApplyFilter();
        UpdateAll();
    }

    private async void RemoveFeature_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: FeatureItem item })
            return;

        var message = item.Feature.ProjectId != null
            ? $"Eliminare \"{item.Name}\" da questo progetto? L'operazione non è reversibile."
            : $"Togliere \"{item.Name}\" dal catalogo e da questo progetto? Gli altri progetti che la usano la mantengono.";
        if (MessageBox.Show(message, "Conferma rimozione", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            await RemoveFeatureAsync(item);
    }

    private async Task RemoveFeatureAsync(FeatureItem item)
    {
        // Drop it from the page first, so an autosave cannot write it back.
        var index = _allFeatureItems.IndexOf(item);
        _allFeatureItems.RemoveAt(index);
        try
        {
            await WaitForSaveAsync();
            await _featureRepo.RemoveAsync(item.Feature);
        }
        catch (Exception ex)
        {
            _allFeatureItems.Insert(Math.Min(index, _allFeatureItems.Count), item);
            ShowFeatureError(ex);
        }
        ApplyFilter();
        UpdateAll();
    }

    private static void ShowFeatureError(Exception ex)
    {
        Log.Error(ex, "Modifica delle funzionalità non riuscita");
        MessageBox.Show("Non è stato possibile salvare la funzionalità. Riprova.", "ByStemo Scope", MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    private async Task WaitForSaveAsync()
    {
        while (_isSaving)
            await Task.Delay(30);
    }

    // A private feature needs the project's id, which a new consultation gets at its first save.
    private async Task<bool> EnsureStoredAsync()
    {
        await WaitForSaveAsync();
        if (_projectId == 0)
            await SaveAsync();
        return _projectId > 0;
    }

    private void CategoryCombo_SelectionChanged(object sender, SelectionChangedEventArgs e) => ApplyFilter();

    private void FeatureSearch_Changed(object sender, TextChangedEventArgs e) => ApplyFilter();

    private void ApplyFilter()
    {
        // Selection events fire while the page is still being built.
        if (!IsInitialized)
            return;

        var search = (FeatureSearch.Text ?? string.Empty).Trim().ToLowerInvariant();
        var category = (CategoryCombo.SelectedItem as ComboBoxItem)?.Content as string ?? "Tutte";

        var source = SourceCombo.SelectedItem as FeatureSource;
        foreach (var item in _allFeatureItems)
            item.CurrentType = CurrentType;

        _filteredItems = _allFeatureItems.Where(item =>
            (source == null || source.Matches(item)) &&
            (category == "Tutte" || item.Category == category) &&
            (string.IsNullOrEmpty(search) ||
             item.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
             (item.Description ?? string.Empty).Contains(search, StringComparison.OrdinalIgnoreCase))).ToList();

        FeaturesList.ItemsSource = _filteredItems;
        NoFeatures.Visibility = _filteredItems.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void OnFeatureChanged(object sender, RoutedEventArgs e) => UpdateAll();
    private void OnPriorityChanged(object sender, SelectionChangedEventArgs e)
    {
        // The first selection only reflects the bound value; it is not an edit.
        if (e.RemovedItems.Count > 0)
            UpdateAll();
    }
    private void OnConstraintChanged(object sender, RoutedEventArgs e) => UpdateAll();
    private void OnInputChanged(object sender, TextChangedEventArgs e) => UpdateAll();

    private void UpdateAll()
    {
        if (!_isLoaded)
            return;

        RefreshEstimate();
        ScheduleSave();
    }

    private void RefreshEstimate()
    {
        var project = BuildProject();
        var (days, cost) = _estimation.Calculate(project, _settings);

        EstimateTotalText.Text = UIHelpers.FormatCurrency(Math.Max(0m, cost - _discount));
        EstimateMetaText.Text = $"{days} giorni · {project.PricedFeatures.Count()} funzionalità"
            + (_discount > 0 ? $" · sconto {UIHelpers.FormatCurrency(_discount)}" : string.Empty);
        ShowDiscountHint(cost);
        ShowBudget(project, cost);
        RefreshHints();

        ClientViewFeatures.ItemsSource = project.PricedFeatures
            .Select(pf => pf.Feature?.Name ?? string.Empty)
            .ToList();
    }

    private void Discount_Changed(object sender, TextChangedEventArgs e)
    {
        if (!_isLoaded)
            return;

        // Only a valid amount within the limit replaces the current one.
        var (_, cost) = _estimation.Calculate(BuildProject(), _settings);
        if (UIHelpers.TryParseAmount(DiscountBox.Text, out var amount) && amount <= MaxDiscount(cost) && amount != _discount)
        {
            _discount = amount;
            UpdateAll();
        }
        else
        {
            ShowDiscountHint(cost);
        }
    }

    private decimal MaxDiscount(decimal cost) => Math.Round(cost * _settings.MaxDiscountPercent / 100m, 2);

    private void ShowDiscountHint(decimal cost)
    {
        var limit = $"{_settings.MaxDiscountPercent:0.##}% ({UIHelpers.FormatCurrency(MaxDiscount(cost))})";
        var valid = UIHelpers.TryParseAmount(DiscountBox.Text, out var amount);
        var applied = valid && amount == _discount;
        var error = !valid ? "Importo non valido: lo sconto non è cambiato."
            : amount > MaxDiscount(cost) ? $"Supera il massimo del {limit}" + (applied ? "." : ": non applicato.")
            : null;

        DiscountHint.Text = error ?? $"Massimo {limit}";
        DiscountHint.SetResourceReference(TextBlock.ForegroundProperty, error == null ? "color-text-muted" : "color-danger");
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
            Status = StatusCombo.SelectedItem is ProjectStatus status ? status : ProjectStatus.Draft,
            Notes = NotesBox.Text,
            Discount = _discount,
            PaymentMode = PaymentModes[Math.Max(0, PaymentCombo.SelectedIndex)],
            BudgetIndicative = _budget,
            Pages = _pages.Select(page => page.ToPage()).ToList(),
            Answers = CurrentAnswers(),
            QuickNotes = _notes.Select(note => note.ToNote()).Where(note => note.Text.Length > 0).ToList(),
            // Not editable here: keep what is already stored.
            TranscriptPath = _existing?.TranscriptPath,
            AudioPath = _existing?.AudioPath
        };

        foreach (var item in _allFeatureItems.Where(item => item.IsSelected))
        {
            var saved = _existing?.ProjectFeatures.FirstOrDefault(pf => pf.FeatureId == item.Feature.Id);
            project.ProjectFeatures.Add(new ProjectFeature
            {
                CustomDays = saved?.CustomDays,
                CustomPrice = saved?.CustomPrice,
                Notes = item.Notes,
                FeatureId = item.Feature.Id,
                Feature = item.Feature,
                Priority = Enum.Parse<FeaturePriority>(item.Priority)
            });
        }

        project.Constraints.AddRange(_constraintItems.Select(item => new ProjectConstraint
        {
            ProjectId = _projectId,
            ConstraintKey = item.Key,
            IsIncluded = item.IsIncluded
        }));

        return project;
    }

    private void ScheduleSave()
    {
        SaveStatus.Text = "Salvataggio...";
        SaveStatus.SetResourceReference(TextBlock.ForegroundProperty, "color-warning");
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
        {
            // Edits made during a save are picked up by the next one.
            _saveTimer.Start();
            return;
        }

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
            project.FinalCost = Math.Max(0m, cost - project.Discount);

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

            await _projectRepo.SavePlanAsync(project);

            SaveStatus.Text = $"Salvato {DateTime.Now:HH:mm:ss}";
            SaveStatus.SetResourceReference(TextBlock.ForegroundProperty, "color-success");
        }
        catch (Exception ex)
        {
            SaveStatus.Text = "Errore nel salvataggio";
            SaveStatus.SetResourceReference(TextBlock.ForegroundProperty, "color-danger");
            Log.Error(ex, "Salvataggio della consulenza non riuscito");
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

    private Project BuildDocument()
    {
        var project = BuildProject();
        project.Client = _client;
        var (days, cost) = _estimation.Calculate(project, _settings);
        project.EstimatedDays = days;
        project.EstimatedCost = cost;
        project.FinalCost = Math.Max(0m, cost - project.Discount);
        project.Id = _projectId;
        return project;
    }

    private static readonly (DocumentKind Kind, string Hint)[] Documents =
    {
        (DocumentKind.Brief, "Funzionalità, priorità e prossimi passi"),
        (DocumentKind.Quote, "Prezzo voce per voce, da firmare"),
        (DocumentKind.Recap, "Decisioni e punti aperti, senza prezzi")
    };

    private void ShowDocumentKind() => DocumentButton.Content = Labels.For(_settings.PreferredDocument);

    private void DocumentMenu_Click(object sender, RoutedEventArgs e)
    {
        var menu = new ContextMenu
        {
            PlacementTarget = DocumentButton,
            Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom,
            // The menu has room around it for its shadow.
            HorizontalOffset = -14
        };
        foreach (var (kind, hint) in Documents)
        {
            var text = new StackPanel();
            text.Children.Add(new TextBlock { Text = Labels.For(kind), FontWeight = FontWeights.SemiBold });
            text.Children.Add(new TextBlock { Text = hint, Style = (Style)FindResource("OptionalLine") });
            var item = new MenuItem { Header = text, IsChecked = kind == _settings.PreferredDocument };
            System.Windows.Automation.AutomationProperties.SetName(item, Labels.For(kind));
            item.Click += (_, _) => ChooseDocument(kind);
            menu.Items.Add(item);
        }
        menu.IsOpen = true;
    }

    // The choice stays for the next consultations too.
    private void ChooseDocument(DocumentKind kind)
    {
        _settings.PreferredDocument = kind;
        ShowDocumentKind();
        try
        {
            SettingsStore.Save(_db, _settings);
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Scelta del documento non salvata");
        }
    }

    private async void GenerateDocument_Click(object sender, RoutedEventArgs e)
    {
        var kind = _settings.PreferredDocument;
        if (kind == DocumentKind.Quote && _estimation.PriceLines(BuildProject(), _settings).Count == 0)
        {
            MessageBox.Show("Scegli almeno una funzionalità per creare il preventivo.", "ByStemo Scope", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        try
        {
            await WaitForSaveAsync();
            await SaveAsync();
            if (_projectId == 0)
                throw new InvalidOperationException("Consulenza non salvata");

            var document = await DocumentArchive.CreateAsync(kind, _db, _pdf, BuildDocument(), _settings, _models.Get(_settings.DocumentModel), ThemeManager.CurrentTheme);
            try
            {
                Process.Start(new ProcessStartInfo(document.PdfPath!) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                Log.Warning(ex, "Documento non aperto");
                MessageBox.Show($"Il documento è pronto, ma non c'è un programma per aprire i PDF.\n\nLo trovi qui:\n{document.PdfPath}", "ByStemo Scope", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Documento {Kind} non generato", kind);
            MessageBox.Show("Non è stato possibile generare il documento. Riprova.", "ByStemo Scope", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void ClientView_Click(object sender, RoutedEventArgs e)
    {
        var project = BuildProject();
        project.Client = _client;
        var (_, cost) = _estimation.Calculate(project, _settings);

        var features = project.PricedFeatures
            .Select(pf => pf.Feature?.Name ?? string.Empty)
            .ToList();

        var window = new Windows.ClientViewWindow(project.Title, features, UIHelpers.FormatCurrency(Math.Max(0m, cost - project.Discount))) { Owner = Window.GetWindow(this) };
        window.ShowDialog();
    }

    private void Back_Click(object sender, RoutedEventArgs e)
    {
        AppServices.Navigation.Navigate(
            new ClientSelectionPage(),
            "Nuova consulenza",
            "Seleziona un cliente per iniziare una nuova consulenza");
    }
}
