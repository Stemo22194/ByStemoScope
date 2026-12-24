namespace ByStemo.Scope.Core.Models;

/// <summary>One version of a generated document: brief, quote or recap.</summary>
public class Quote
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public DocumentKind Kind { get; set; }
    public int Version { get; set; } = 1;
    public int? TotalDays { get; set; }
    public decimal? TotalCost { get; set; }
    public decimal Discount { get; set; }
    public decimal? FinalCost { get; set; }
    public QuoteStatus Status { get; set; } = QuoteStatus.Draft;
    public string? PdfPath { get; set; }
    public DateTime? SentAt { get; set; }
    /// <summary>The address it was sent to.</summary>
    public string? SentTo { get; set; }
    public DateTime? OpenedAt { get; set; }
    public DateTime? RespondedAt { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}