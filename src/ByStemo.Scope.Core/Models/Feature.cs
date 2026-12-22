namespace ByStemo.Scope.Core.Models;

public class Feature
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public FeatureCategory Category { get; set; }
    public ProjectType? ProjectType { get; set; }
    public double EstimatedDays { get; set; } = 1;
    public decimal? BasePrice { get; set; }
    public bool IsMandatory { get; set; }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
}