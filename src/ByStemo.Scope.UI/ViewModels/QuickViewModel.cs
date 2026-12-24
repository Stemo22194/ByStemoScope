using System;
using System.Windows;
using ByStemo.Scope.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ByStemo.Scope.UI.ViewModels;

/// <summary>One thing the quick line can do with the typed text.</summary>
public record QuickChoice(string Label, string Detail, FeatureItem? Feature = null, ConstraintItem? Constraint = null, NoteKind Kind = NoteKind.Note);

public class NoteItem : ObservableObject
{
    private string _text;

    public NoteItem(QuickNote note)
    {
        _text = note.Text;
        Kind = note.Kind;
        CreatedAt = note.CreatedAt;
    }

    public event Action? Changed;

    public NoteKind Kind { get; set; }
    public DateTime CreatedAt { get; }
    public string Source => CreatedAt.Date == DateTime.Today ? $"Appunto delle {CreatedAt:HH:mm}" : $"Appunto del {CreatedAt:dd/MM HH:mm}";
    public Visibility DecideVisibility => Kind == NoteKind.Decided ? Visibility.Collapsed : Visibility.Visible;
    public Visibility ReopenVisibility => Kind == NoteKind.ToClarify ? Visibility.Collapsed : Visibility.Visible;

    public string Text
    {
        get => _text;
        set { if (SetProperty(ref _text, value)) Changed?.Invoke(); }
    }

    public QuickNote ToNote() => new() { Text = _text.Trim(), Kind = Kind, CreatedAt = CreatedAt };
}

/// <summary>An open point that comes from a page or from a guided question.</summary>
public record OpenPoint(string Source, string Text, string Action, PlanItem? Page = null, QuestionItem? Question = null);
