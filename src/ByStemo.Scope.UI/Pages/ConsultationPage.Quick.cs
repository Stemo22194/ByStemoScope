using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using ByStemo.Scope.Core.Models;
using ByStemo.Scope.UI.ViewModels;

namespace ByStemo.Scope.UI.Pages;

/// <summary>The quick line, and the summary to read with the client.</summary>
public partial class ConsultationPage
{
    private readonly List<NoteItem> _notes = new();
    private readonly DispatcherTimer _resultTimer = new() { Interval = TimeSpan.FromSeconds(6) };
    private IInputElement? _focusBeforeQuick;
    private Action? _undoQuick;

    // ---- Quick line

    public void FocusQuickLine()
    {
        if (Keyboard.FocusedElement != QuickBox)
            _focusBeforeQuick = Keyboard.FocusedElement;
        QuickBox.Focus();
        QuickBox.SelectAll();
    }

    private void Quick_Changed(object sender, TextChangedEventArgs e)
    {
        var text = QuickBox.Text.Trim();
        if (!_isLoaded || text.Length == 0)
        {
            QuickPopup.IsOpen = false;
            return;
        }

        _resultTimer.Stop();
        QuickResult.Visibility = Visibility.Collapsed;
        QuickList.Visibility = Visibility.Visible;
        QuickList.ItemsSource = QuickChoices(text);
        QuickList.SelectedIndex = 0;
        QuickPopup.IsOpen = true;
    }

    // The first choice is what Enter does: the feature when every word points to it, a note otherwise.
    private List<QuickChoice> QuickChoices(string text)
    {
        var words = ClientWords.Split(text);
        var found = _allFeatureItems.GroupBy(item => item.Name).Select(group => FindFeature(group.Key)!)
            .Select(item => (Scores: words.Select(word => ClientWords.Score(word, item.Name)).ToList(),
                ForThisType: item.Feature.ProjectType is not { } type || type == CurrentType,
                Choice: new QuickChoice(item.Name, item.IsSelected ? "Già nella proposta" : "Aggiungi", Feature: item)))
            .Concat(_constraintItems.Select(item => (words.Select(word => ClientWords.Score(word, item.Label)).ToList(), true,
                new QuickChoice(item.Label, item.IsIncluded ? "Già incluso" : "Includi", Constraint: item))))
            .Where(x => x.Item1.Any(score => score > 0))
            .OrderByDescending(x => x.Item1.Sum()).ThenByDescending(x => x.Item2)
            .ToList();
        var exact = found.Where(x => x.Item1.All(score => score > 0)).Select(x => x.Item3).Take(4).ToList();

        var notes = new List<QuickChoice>
        {
            new("Appunto", "Salva il testo"),
            new("Da chiarire", "Salva il testo", Kind: NoteKind.ToClarify),
            new("Deciso", "Salva il testo", Kind: NoteKind.Decided)
        };
        // A question is something to clear up, even when it names a feature.
        if (text.EndsWith('?'))
        {
            notes.Reverse(0, 2);
            return notes.Concat(exact).ToList();
        }
        return exact.Count > 0 ? exact.Concat(notes).ToList() : notes.Concat(found.Select(x => x.Item3).Take(2)).ToList();
    }

    private void Quick_KeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Down when QuickList.Items.Count > 0:
                QuickList.SelectedIndex = (QuickList.SelectedIndex + 1) % QuickList.Items.Count;
                break;
            case Key.Up when QuickList.Items.Count > 0:
                QuickList.SelectedIndex = (QuickList.SelectedIndex + QuickList.Items.Count - 1) % QuickList.Items.Count;
                break;
            case Key.Enter:
                if (QuickBox.Text.Trim().Length > 0 && QuickList.SelectedItem is QuickChoice choice)
                    ApplyQuick(choice);
                break;
            case Key.Escape:
                QuickBox.Clear();
                QuickPopup.IsOpen = false;
                _focusBeforeQuick?.Focus();
                break;
            default:
                return;
        }
        e.Handled = true;
    }

    private void Quick_Pick(object sender, MouseButtonEventArgs e)
    {
        if ((e.OriginalSource as FrameworkElement)?.DataContext is not QuickChoice choice)
            return;
        ApplyQuick(choice);
        e.Handled = true;
    }

    private void Quick_LostFocus(object sender, KeyboardFocusChangedEventArgs e) => QuickPopup.IsOpen = false;

    private void ApplyQuick(QuickChoice choice)
    {
        var text = QuickBox.Text.Trim();
        string result;
        _undoQuick = null;

        if (choice.Feature is { } feature)
        {
            result = feature.IsSelected ? $"{feature.Name} è già nella proposta." : $"Aggiunta alla proposta: {feature.Name}.";
            if (!feature.IsSelected)
            {
                feature.IsSelected = true;
                _undoQuick = () => feature.IsSelected = false;
            }
        }
        else if (choice.Constraint is { } constraint)
        {
            result = constraint.IsIncluded ? $"{constraint.Label}: già incluso." : $"{constraint.Label}: incluso.";
            if (!constraint.IsIncluded)
            {
                Include(constraint, true);
                _undoQuick = () => Include(constraint, false);
            }
        }
        else
        {
            var note = Watch(new NoteItem(new QuickNote { Text = text, Kind = choice.Kind }));
            _notes.Add(note);
            _undoQuick = () => _notes.Remove(note);
            result = $"{choice.Label} salvato.";
            if (choice.Kind == NoteKind.ToClarify) result = "Salvato tra i punti da chiarire.";
        }

        if (_undoQuick != null)
            QuickApplied();
        QuickBox.Clear();
        ShowQuickResult(result);
    }

    private void QuickApplied()
    {
        ApplyFilter();
        UpdateAll();
        RefreshSection();
    }

    private void ShowQuickResult(string text)
    {
        QuickList.ItemsSource = null;
        QuickList.Visibility = Visibility.Collapsed;
        QuickResult.Visibility = Visibility.Visible;
        QuickResultText.Text = text;
        QuickUndo.Visibility = _undoQuick == null ? Visibility.Collapsed : Visibility.Visible;
        QuickPopup.IsOpen = true;
        _resultTimer.Stop();
        _resultTimer.Tick -= HideQuickResult;
        _resultTimer.Tick += HideQuickResult;
        _resultTimer.Start();
    }

    private void HideQuickResult(object? sender, EventArgs e)
    {
        _resultTimer.Stop();
        QuickPopup.IsOpen = false;
    }

    private void QuickUndo_Click(object sender, RoutedEventArgs e)
    {
        if (_undoQuick == null)
            return;
        _undoQuick();
        _undoQuick = null;
        QuickApplied();
        ShowQuickResult("Annullato.");
    }

    // ---- Summary

    private NoteItem Watch(NoteItem note)
    {
        note.Changed += ScheduleSave;
        return note;
    }

    private void ShowSummary()
    {
        static Visibility When(bool condition) => condition ? Visibility.Visible : Visibility.Collapsed;
        List<NoteItem> Of(NoteKind kind) => _notes.Where(note => note.Kind == kind).ToList();

        var open = Of(NoteKind.ToClarify);
        var points = _pages.Where(page => page.ToClarify)
            .Select(page => new OpenPoint("Pagina", page.DisplayName, "Chiarito", Page: page))
            .Concat(_questions.Where(question => question.Answer == GuidedQuestions.ToClarify)
                .Select(question => new OpenPoint("Domanda guida", question.Text, "Rispondi", Question: question)))
            .ToList();
        OpenNotes.ItemsSource = open;
        OpenPoints.ItemsSource = points;
        var count = open.Count + points.Count;
        OpenTitle.Text = count == 0 ? "Da chiarire" : $"Da chiarire ({count})";
        NoOpenPoints.Visibility = When(count == 0);

        DecidedNotes.ItemsSource = Of(NoteKind.Decided);
        DecidedSection.Visibility = When(DecidedNotes.Items.Count > 0);
        PlainNotes.ItemsSource = Of(NoteKind.Note);
        NotesSection.Visibility = When(PlainNotes.Items.Count > 0);

        var agreed = PlanSummary.Agreed(BuildProject());
        AgreedSections.ItemsSource = agreed;
        NothingAgreed.Visibility = When(agreed.Count == 0);
    }

    private void NoteDecide_Click(object sender, RoutedEventArgs e) => MoveNote(sender, NoteKind.Decided);
    private void NoteReopen_Click(object sender, RoutedEventArgs e) => MoveNote(sender, NoteKind.ToClarify);

    private void MoveNote(object sender, NoteKind kind)
    {
        ((NoteItem)((FrameworkElement)sender).DataContext).Kind = kind;
        ShowSummary();
        ScheduleSave();
    }

    private void NoteRemove_Click(object sender, RoutedEventArgs e)
    {
        var note = (NoteItem)((FrameworkElement)sender).DataContext;
        if (MessageBox.Show($"Eliminare l'appunto \"{note.Text}\"? L'operazione non è reversibile.", "Conferma eliminazione",
                MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            RemoveNote(note);
    }

    private void RemoveNote(NoteItem note)
    {
        _notes.Remove(note);
        ShowSummary();
        ScheduleSave();
    }

    private void OpenPoint_Click(object sender, RoutedEventArgs e)
    {
        var point = (OpenPoint)((FrameworkElement)sender).DataContext;
        if (point.Page != null)
        {
            point.Page.ToClarify = false;
            ShowSummary();
        }
        else if (point.Question != null)
        {
            QuestionsTab.IsChecked = true;
            UpdateLayout();
            (QuestionsList.ItemContainerGenerator.ContainerFromItem(point.Question) as FrameworkElement)?.BringIntoView();
        }
    }
}
