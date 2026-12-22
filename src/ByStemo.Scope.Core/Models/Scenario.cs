namespace ByStemo.Scope.Core.Models;

public class Scenario
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public string Name { get; set; } = string.Empty;
    public List<int> FeatureIds { get; set; } = new();
    public int? EstimatedDays { get; set; }
    public decimal? EstimatedCost { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}