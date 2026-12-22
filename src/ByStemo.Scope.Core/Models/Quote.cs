namespace ByStemo.Scope.Core.Models;

public class Quote
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public int Version { get; set; } = 1;
    public int? TotalDays { get; set; }
    public decimal? TotalCost { get; set; }
    public decimal Discount { get; set; }
    public decimal? FinalCost { get; set; }
    public QuoteStatus Status { get; set; } = QuoteStatus.Draft;
    public string? PdfPath { get; set; }
    public DateTime? SentAt { get; set; }
    public DateTime? OpenedAt { get; set; }
    public DateTime? RespondedAt { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}