namespace ByStemo.Scope.Core.Models;

public class ProjectPage
{
    public string Name { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public bool ToClarify { get; set; }

    /// <summary>Features that appear in this page.</summary>
    public List<int> FeatureIds { get; set; } = new();
}
