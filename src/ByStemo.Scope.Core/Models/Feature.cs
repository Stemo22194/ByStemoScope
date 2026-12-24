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

    /// <summary>Set when the feature belongs to a single project; null means global catalogue.</summary>
    public int? ProjectId { get; set; }

    /// <summary>Added by the user rather than shipped with the app.</summary>
    public bool IsCustom { get; set; }
}