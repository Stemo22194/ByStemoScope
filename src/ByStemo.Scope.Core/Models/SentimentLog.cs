namespace ByStemo.Scope.Core.Models;

public class SentimentLog
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public int SegmentIndex { get; set; }
    public string Text { get; set; } = string.Empty;
    public double Score { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}