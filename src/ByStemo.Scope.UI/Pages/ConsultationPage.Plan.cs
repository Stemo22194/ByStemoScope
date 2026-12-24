using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ByStemo.Scope.Core.Models;
using ByStemo.Scope.UI.ViewModels;

namespace ByStemo.Scope.UI.Pages;

/// <summary>Guided questions, pages with their notes, and the client's budget.</summary>
public partial class ConsultationPage
{
    // Answers of every type are kept, so changing the project type back does not lose them.
    private readonly Dictionary<string, string> _answers = new();
    private readonly ObservableCollection<PlanItem> _pages = new();
    private List<QuestionItem> _questions = new();
    private decimal? _budget;
    private bool _isSelecting;

    private void LoadPlan()
    {
        foreach (var (key, answer) in _existing?.Answers ?? new())
            _answers[key] = answer;
        foreach (var page in _existing?.Pages ?? new())
            _pages.Add(Watch(new PlanItem(page)));
        foreach (var note in _existing?.QuickNotes ?? new())
            _notes.Add(Watch(new NoteItem(note)));

        PagesList.ItemsSource = _pages;
        BuildQuestions();
        ShowPageIdeas();
    }

    private void Section_Changed(object sender, RoutedEventArgs e)
    {
        if (!IsInitialized)
            return;

        static Visibility When(bool condition) => condition ? Visibility.Visible : Visibility.Collapsed;
        var pages = PagesTab.IsChecked == true;
        var summary = SummaryTab.IsChecked == true;
        FeaturesPanel.Visibility = When(FeaturesTab.IsChecked == true);
        QuestionsPanel.Visibility = When(QuestionsTab.IsChecked == true);
        PagesPanel.Visibility = When(pages);
        SummaryPanel.Visibility = When(summary);
        EstimatePanel.Visibility = When(!pages && !summary);
        RefreshSection();
    }

    // These two sections are lists built from the rest of the page.
    private void RefreshSection()
    {
        if (PagesTab.IsChecked == true) ShowPlanFeatures();
        if (SummaryTab.IsChecked == true) ShowSummary();
    }

    // Edits are saved after a short pause: do not lose the last ones when leaving.
    private async void SavePending(object? sender, EventArgs e)
    {
        if (!_saveTimer.IsEnabled)
            return;
        _saveTimer.Stop();
        await SaveAsync();
    }

    // ---- Guided questions

    private Dictionary<string, string> CurrentAnswers()
        => _answers.Where(answer => !string.IsNullOrWhiteSpace(answer.Value)).ToDictionary(x => x.Key, x => x.Value);

    private void BuildQuestions()
    {
        string? section = null;
        _questions = GuidedQuestions.For(CurrentType).Select(question =>
        {
            var item = new QuestionItem(question, _answers.GetValueOrDefault(question.Key, string.Empty), question.Section != section);
            section = question.Section;
            item.Changed += () =>
            {
                _answers[question.Key] = item.Answer;
                UpdateAll();
            };
            return item;
        }).ToList();
        QuestionsList.ItemsSource = _questions;
        RefreshHints();
    }

    private void RefreshHints()
    {
        foreach (var item in _questions)
            item.Hints = item.Question.Hints.Where(hint => hint.Answer == item.Answer).Select(ToItem).OfType<HintItem>().ToList();

        AnsweredText.Text = $"{_questions.Count(item => item.IsAnswered)} di {_questions.Count} risposte";
    }

    private HintItem? ToItem(AnswerHint hint)
    {
        if (hint.Constraint != null)
            return new HintItem(Labels.ForConstraint(hint.Constraint), hint, _constraintItems.Any(x => x.Key == hint.Constraint && x.IsIncluded));

        // Nothing to suggest when the entry was renamed or taken out of the catalogue.
        return FindFeature(hint.Feature!) is { } feature ? new HintItem(feature.Name, hint, feature.IsSelected) : null;
    }

    // The same name can exist for more than one type: the chosen one wins, then that of the project type.
    private FeatureItem? FindFeature(string name)
        => _allFeatureItems.Where(item => item.Name == name)
            .OrderByDescending(item => item.IsSelected)
            .ThenByDescending(item => item.Feature.ProjectType == CurrentType)
            .FirstOrDefault();

    private void Hint_Click(object sender, RoutedEventArgs e)
    {
        var hint = ((HintItem)((FrameworkElement)sender).DataContext).Hint;
        if (hint.Constraint != null)
        {
            Include(_constraintItems.First(x => x.Key == hint.Constraint), true);
        }
        else if (FindFeature(hint.Feature!) is { } feature)
        {
            feature.IsSelected = true;
            ApplyFilter();
        }
        UpdateAll();
    }

    private void Include(ConstraintItem constraint, bool included)
    {
        constraint.IsIncluded = included;
        ConstraintsList.ItemsSource = null;
        ConstraintsList.ItemsSource = _constraintItems;
    }

    // ---- Pages and notes

    private string[] IdeasForType() => CurrentType switch
    {
        ProjectType.Vetrina => new[] { "Home", "Chi siamo", "Servizi", "Portfolio", "Contatti", "Blog", "Privacy e cookie" },
        ProjectType.ECommerce => new[] { "Home", "Categoria", "Scheda prodotto", "Carrello", "Pagamento", "Area cliente", "Contatti", "Resi e spedizioni" },
        ProjectType.Gestionale => new[] { "Accesso", "Dashboard", "Elenco", "Scheda di dettaglio", "Report", "Utenti", "Impostazioni" },
        ProjectType.AppMobile => new[] { "Benvenuto", "Accesso", "Home", "Ricerca", "Dettaglio", "Profilo", "Notifiche" },
        ProjectType.IntegrazioneApi => new[] { "Pannello di controllo", "Storico", "Configurazione" },
        _ => new[] { "Home", "Accesso", "Impostazioni" }
    };

    private void ShowPageIdeas()
    {
        PageIdeas.ItemsSource = IdeasForType()
            .Where(idea => _pages.All(page => !string.Equals(page.Name.Trim(), idea, StringComparison.OrdinalIgnoreCase))).ToList();
        PagesTitle.Text = _pages.Count == 0 ? "Pagine" : $"Pagine ({_pages.Count})";
    }

    private PlanItem Watch(PlanItem item)
    {
        item.Changed += ScheduleSave;
        return item;
    }

    private void ShowPlanFeatures()
    {
        var selected = SelectedPlanItem;
        var items = _allFeatureItems.Where(item => item.IsSelected).Select(item => Watch(new PlanItem(item))).ToList();
        PlanFeaturesList.ItemsSource = items;
        NoPlanFeatures.Visibility = items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        if (selected?.Feature != null)
            PlanFeaturesList.SelectedItem = items.FirstOrDefault(item => item.Feature == selected.Feature);
        else if (selected == null && _pages.Count > 0)
            PagesList.SelectedIndex = 0;
        ShowPlanEditor();
    }

    private PlanItem? SelectedPlanItem => (PagesList.SelectedItem ?? PlanFeaturesList.SelectedItem) as PlanItem;

    // Two lists, one selection.
    private void PlanItem_Selected(object sender, SelectionChangedEventArgs e)
    {
        if (_isSelecting)
            return;

        _isSelecting = true;
        if (((ListBox)sender).SelectedItem != null)
            (sender == PagesList ? PlanFeaturesList : PagesList).SelectedItem = null;
        _isSelecting = false;
        ShowPlanEditor();
    }

    private void ShowPlanEditor()
    {
        var item = SelectedPlanItem;
        PlanEditor.DataContext = item;
        PlanEditor.Visibility = item == null ? Visibility.Collapsed : Visibility.Visible;
        NoPlanItem.Visibility = item == null ? Visibility.Visible : Visibility.Collapsed;
        ShowPageFeatures();
    }

    private void ShowPageFeatures()
        => PageFeatures.ItemsSource = SelectedPlanItem is { Feature: null } page
            ? _allFeatureItems.Where(item => item.IsSelected)
                .Select(item => new PageFeatureItem(page, item)).ToList()
            : null;

    private void AddPage(string name)
    {
        name = name.Trim();
        if (!_isLoaded || name.Length == 0)
            return;

        var page = Watch(new PlanItem(new ProjectPage { Name = name }));
        _pages.Add(page);
        PagesList.SelectedItem = page;
        ShowPageIdeas();
        ScheduleSave();
    }

    private void AddPage_Click(object sender, RoutedEventArgs e)
    {
        AddPage(NewPageBox.Text);
        NewPageBox.Clear();
        NewPageBox.Focus();
    }

    private void NewPage_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
            return;
        AddPage_Click(sender, e);
        e.Handled = true;
    }

    private void PageIdea_Click(object sender, RoutedEventArgs e)
        => AddPage((string)((FrameworkElement)sender).DataContext);

    private void PageUp_Click(object sender, RoutedEventArgs e) => MovePage(-1);
    private void PageDown_Click(object sender, RoutedEventArgs e) => MovePage(1);

    private void MovePage(int step)
    {
        var from = PagesList.SelectedIndex;
        var to = from + step;
        if (from < 0 || to < 0 || to >= _pages.Count)
            return;
        _pages.Move(from, to);
        ScheduleSave();
    }

    private void RemovePage_Click(object sender, RoutedEventArgs e)
    {
        if (PagesList.SelectedItem is not PlanItem page)
            return;
        if (!string.IsNullOrWhiteSpace(page.Notes) &&
            MessageBox.Show($"Eliminare \"{page.DisplayName}\" e i suoi appunti? L'operazione non è reversibile.", "Conferma eliminazione",
                MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;
        RemovePage(page);
    }

    private void RemovePage(PlanItem page)
    {
        var index = _pages.IndexOf(page);
        _pages.Remove(page);
        PagesList.SelectedIndex = Math.Min(index, _pages.Count - 1);
        ShowPageIdeas();
        ScheduleSave();
    }

    // ---- Budget

    private void Budget_Changed(object sender, TextChangedEventArgs e)
    {
        if (!_isLoaded)
            return;

        // An invalid amount is flagged and leaves the stored one as it is.
        if (UIHelpers.TryParseAmount(BudgetBox.Text, out var amount))
        {
            var budget = amount == 0 ? (decimal?)null : amount;
            if (budget != _budget)
            {
                _budget = budget;
                UpdateAll();
                return;
            }
        }
        RefreshEstimate();
    }

    private void ShowBudget(Project project, decimal cost)
    {
        DeferList.ItemsSource = null;
        if (!UIHelpers.TryParseAmount(BudgetBox.Text, out _))
        {
            ShowBudgetHint("Importo non valido: il budget non è cambiato.", "color-danger");
            return;
        }
        if (_budget is not { } budget)
        {
            ShowBudgetHint("Lo vedi solo tu: non compare nei documenti.", "color-text-muted");
            return;
        }

        var over = Math.Max(0m, cost - _discount) - budget;
        if (over <= 0)
        {
            ShowBudgetHint(over == 0 ? "La stima coincide con il budget." : $"Rientra: restano {UIHelpers.FormatCurrency(-over)}.", "color-success");
            return;
        }

        var missing = over;
        var defer = new List<DeferItem>();
        foreach (var group in DeferCandidates(project, cost))
        {
            var left = group.ToList();
            while (missing > 0 && left.Count > 0)
            {
                // The cheapest one that closes the gap by itself, or else the biggest saving.
                var next = left.LastOrDefault(item => item.Saving >= missing) ?? left[0];
                left.Remove(next);
                defer.Add(next);
                missing -= next.Saving;
            }
        }
        ShowBudgetHint($"Supera il budget di {UIHelpers.FormatCurrency(over)}."
            + (defer.Count == 0 ? " Restano solo funzionalità essenziali."
                : missing > 0 ? $" Anche rimandando queste mancano {UIHelpers.FormatCurrency(missing)}."
                : " Per rientrare puoi rimandare:"), "color-danger");
        DeferList.ItemsSource = defer;
    }

    // Optional ones before important ones, each group by saving. Essential ones are never proposed.
    private IEnumerable<IEnumerable<DeferItem>> DeferCandidates(Project project, decimal cost)
    {
        var candidates = new List<(FeaturePriority Priority, DeferItem Item)>();
        foreach (var pf in project.ProjectFeatures.Where(pf => pf.Priority is FeaturePriority.Could or FeaturePriority.Should).ToList())
        {
            var priority = pf.Priority;
            pf.Priority = FeaturePriority.Wont;
            var saving = cost - _estimation.Calculate(project, _settings).TotalCost;
            pf.Priority = priority;
            if (saving > 0)
                candidates.Add((priority, new DeferItem(_allFeatureItems.First(item => item.Feature.Id == pf.FeatureId), saving)));
        }
        return candidates.GroupBy(x => x.Priority).OrderByDescending(group => group.Key == FeaturePriority.Could)
            .Select(group => group.Select(x => x.Item).OrderByDescending(item => item.Saving));
    }

    private void ShowBudgetHint(string text, string colorKey)
    {
        BudgetHint.Text = text;
        BudgetHint.SetResourceReference(TextBlock.ForegroundProperty, colorKey);
    }

    private void Defer_Click(object sender, RoutedEventArgs e)
    {
        ((DeferItem)((FrameworkElement)sender).DataContext).Feature.Priority = FeaturePriority.Wont.ToString();
        ApplyFilter();
        UpdateAll();
    }
}
