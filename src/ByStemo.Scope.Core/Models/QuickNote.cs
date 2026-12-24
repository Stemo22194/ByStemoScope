namespace ByStemo.Scope.Core.Models;

public enum NoteKind { Note, ToClarify, Decided }

/// <summary>A line jotted down during the meeting.</summary>
public class QuickNote
{
    public string Text { get; set; } = string.Empty;
    public NoteKind Kind { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
