using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using ByStemo.Scope.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ByStemo.Scope.UI.ViewModels;

public class QuestionItem : ObservableObject
{
    private string _answer;
    private IReadOnlyList<HintItem> _hints = Array.Empty<HintItem>();

    public QuestionItem(GuidedQuestion question, string answer, bool startsSection)
    {
        Question = question;
        _answer = answer;
        SectionVisibility = startsSection ? Visibility.Visible : Visibility.Collapsed;
        Options = question.Options.Select(option => new OptionItem(this, option)).ToList();
    }

    public event Action? Changed;

    public GuidedQuestion Question { get; }
    public IReadOnlyList<OptionItem> Options { get; }
    public string Section => Question.Section;
    public string Text => Question.Text;
    public Visibility SectionVisibility { get; }
    public Visibility OptionsVisibility => Options.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
    public Visibility TextVisibility => Options.Count > 0 ? Visibility.Collapsed : Visibility.Visible;
    public bool IsAnswered => !string.IsNullOrWhiteSpace(_answer);

    /// <summary>The chosen option or the typed text; empty when there is no answer.</summary>
    public string Answer
    {
        get => _answer;
        set
        {
            if (!SetProperty(ref _answer, value)) return;
            foreach (var option in Options) option.Refresh();
            Changed?.Invoke();
        }
    }

    public IReadOnlyList<HintItem> Hints
    {
        get => _hints;
        set { if (!_hints.SequenceEqual(value)) SetProperty(ref _hints, value); }
    }
}

public class OptionItem : ObservableObject
{
    private readonly QuestionItem _question;

    public OptionItem(QuestionItem question, string label)
    {
        _question = question;
        Label = label;
    }

    public string Label { get; }

    /// <summary>One answer at a time: ticking this one clears the others, unticking it leaves no answer.</summary>
    public bool IsChosen
    {
        get => _question.Answer == Label;
        set { if (value != IsChosen) _question.Answer = value ? Label : string.Empty; }
    }

    public void Refresh() => OnPropertyChanged(nameof(IsChosen));
}

/// <summary>Something an answer suggests adding to the proposal.</summary>
public record HintItem(string Label, AnswerHint Hint, bool IsAdded)
{
    public Visibility AddVisibility => IsAdded ? Visibility.Collapsed : Visibility.Visible;
    public Visibility AddedVisibility => IsAdded ? Visibility.Visible : Visibility.Collapsed;
}

/// <summary>A page to design, or an agreed feature, with its notes.</summary>
public class PlanItem : ObservableObject
{
    private string _name;
    private string _notes;
    private bool _toClarify;

    public PlanItem(ProjectPage page)
    {
        _name = page.Name;
        _notes = page.Notes ?? string.Empty;
        _toClarify = page.ToClarify;
        FeatureIds = page.FeatureIds.ToHashSet();
    }

    public PlanItem(FeatureItem feature)
    {
        Feature = feature;
        _name = feature.Name;
        _notes = feature.Notes ?? string.Empty;
    }

    public event Action? Changed;

    public FeatureItem? Feature { get; }
    public HashSet<int> FeatureIds { get; } = new();
    public Visibility PageVisibility => Feature == null ? Visibility.Visible : Visibility.Collapsed;
    public Visibility FeatureVisibility => Feature == null ? Visibility.Collapsed : Visibility.Visible;
    public string DisplayName => string.IsNullOrWhiteSpace(_name) ? "Senza nome" : _name;
    public string Preview => _notes.Trim().Split('\n')[0].Trim();
    public Visibility ClarifyVisibility => _toClarify ? Visibility.Visible : Visibility.Collapsed;

    public string Name
    {
        get => _name;
        set
        {
            if (!SetProperty(ref _name, value)) return;
            OnPropertyChanged(nameof(DisplayName));
            Changed?.Invoke();
        }
    }

    public string Notes
    {
        get => _notes;
        set
        {
            if (!SetProperty(ref _notes, value)) return;
            if (Feature != null) Feature.Notes = value;
            OnPropertyChanged(nameof(Preview));
            Changed?.Invoke();
        }
    }

    public bool ToClarify
    {
        get => _toClarify;
        set
        {
            if (!SetProperty(ref _toClarify, value)) return;
            OnPropertyChanged(nameof(ClarifyVisibility));
            Changed?.Invoke();
        }
    }

    public void Link(int featureId, bool linked)
    {
        if (linked ? FeatureIds.Add(featureId) : FeatureIds.Remove(featureId))
            Changed?.Invoke();
    }

    public ProjectPage ToPage() => new()
    {
        Name = _name.Trim(),
        Notes = _notes,
        ToClarify = _toClarify,
        FeatureIds = FeatureIds.ToList()
    };
}

/// <summary>A feature that can be placed in the open page.</summary>
public class PageFeatureItem
{
    private readonly PlanItem _page;
    private readonly int _id;

    public PageFeatureItem(PlanItem page, FeatureItem feature)
    {
        _page = page;
        _id = feature.Feature.Id;
        Name = feature.Name;
    }

    public string Name { get; }

    public bool IsLinked
    {
        get => _page.FeatureIds.Contains(_id);
        set => _page.Link(_id, value);
    }
}

/// <summary>A feature to put off so that the estimate fits the budget.</summary>
public record DeferItem(FeatureItem Feature, decimal Saving)
{
    public string Name => Feature.Name;
    public string Label => $"Rimanda {Feature.Name}";
    public string Detail => $"-{UIHelpers.FormatCurrency(Saving)}";
}
