namespace ByStemo.Scope.Core.Models;

public class ProjectFeature
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public int FeatureId { get; set; }
    public FeaturePriority Priority { get; set; } = FeaturePriority.Should;
    public double? CustomDays { get; set; }
    public decimal? CustomPrice { get; set; }
    public string? Notes { get; set; }

    public Feature? Feature { get; set; }
    public double EffectiveDays => CustomDays ?? Feature?.EstimatedDays ?? 0;
}